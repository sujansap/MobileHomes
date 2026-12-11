using MobileHomes.Application.Common;
using MobileHomes.Application.Residents;
using MobileHomes.Application.Users;
using MobileHomes.Domain.Notes;

namespace MobileHomes.Application.Notes;

public sealed class NoteService(
    INoteRepository notes,
    INoteCategoryRepository categories,
    ILotRepository lots,
    IResidentRepository residents,
    IQueryRunner runner,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IIdentityService identity,
    IClock clock)
{
    public const int PreviewLength = 160;

    public async Task<PagedResult<NoteListItem>> SearchAsync(NoteQuery q, CancellationToken ct)
    {
        var page = Paging.NormalizePage(q.Page);
        var query = notes.Query();

        if (!q.IncludeVoided)
        {
            query = query.Where(n => n.VoidedAt == null);
        }

        if (q.General)
        {
            query = query.Where(n => n.LotId == null);
        }
        else if (q.Lot is { } lotNumber)
        {
            var lotId = await FindLotIdAsync(lotNumber, ct);
            query = lotId is null ? query.Where(_ => false) : query.Where(n => n.LotId == lotId);
        }

        if (q.ResidentId is { } residentId)
        {
            query = query.Where(n => n.ResidentId == residentId);
        }

        if (q.CategoryId is { } categoryId)
        {
            query = query.Where(n => n.CategoryId == categoryId);
        }

        query = q.Status switch
        {
            NoteStatusFilter.None => query.Where(n => n.Status == null),
            NoteStatusFilter.Open => query.Where(n => n.Status == NoteStatus.Open),
            NoteStatusFilter.InProgress => query.Where(n => n.Status == NoteStatus.InProgress),
            NoteStatusFilter.Resolved => query.Where(n => n.Status == NoteStatus.Resolved),
            NoteStatusFilter.OpenItems => query.Where(n => n.Status == NoteStatus.Open || n.Status == NoteStatus.InProgress),
            _ => query,
        };

        // PostgreSQL timestamptz parameters must be UTC.
        if (q.From?.ToUniversalTime() is { } from)
        {
            query = query.Where(n => n.OccurredAt >= from);
        }

        if (q.To?.ToUniversalTime() is { } to)
        {
            query = query.Where(n => n.OccurredAt < to);
        }

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            query = query.Where(n => n.Text.ToLower().Contains(term));
        }

        var total = await runner.CountAsync(query, ct);
        var items = await runner.ToListAsync(
            query.OrderByDescending(n => n.OccurredAt).ThenByDescending(n => n.CreatedAt).PageOf(page), ct);

        var names = await LoadNamesAsync(items, ct);
        return new PagedResult<NoteListItem>(
            items.Select(n => new NoteListItem(
                n.Id,
                n.OccurredAt,
                n.LotId is { } l ? names.LotNumbers.GetValueOrDefault(l) : null,
                n.ResidentId is { } r ? names.Resident(r) : null,
                names.Categories.GetValueOrDefault(n.CategoryId, "?"),
                n.Status,
                Preview(n.Text),
                names.User(n.AuthorUserId).Name,
                n.FollowUps.Count,
                n.EditedAt is not null,
                n.IsVoid)).ToList(),
            total,
            page,
            Paging.PageSize);
    }

    public async Task<NoteDetail> GetAsync(Guid id, CancellationToken ct) =>
        await ToDetailAsync(await RequireAsync(id, ct), ct);

    public async Task<NoteDetail> CreateAsync(CreateNoteInput input, CancellationToken ct)
    {
        var userId = RequireUserId();
        var now = clock.UtcNow;
        var content = await BuildContentAsync(
            input.OccurredAt ?? now, input.Text, input.CategoryId, input.NewCategoryName, input.LotNumber, input.ResidentId, ct);

        var note = Note.Create(content, input.Status, userId, now);
        notes.Add(note);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(note, ct);
    }

    public async Task<NoteDetail> EditAsync(Guid id, EditNoteInput input, CancellationToken ct)
    {
        var note = await RequireAsync(id, ct);
        if (!MayEdit(note))
        {
            throw new ForbiddenException("note.edit_forbidden", "Only the author, Owner or Staff can edit this note.");
        }

        var content = await BuildContentAsync(
            input.OccurredAt, input.Text, input.CategoryId, input.NewCategoryName, input.LotNumber, input.ResidentId, ct);
        note.Edit(content, RequireUserId(), clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(note, ct);
    }

    public async Task<NoteDetail> AddFollowUpAsync(Guid id, FollowUpInput input, CancellationToken ct)
    {
        var note = await RequireAsync(id, ct);
        note.AddFollowUp(input.Text, input.Status, RequireUserId(), clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(note, ct);
    }

    public async Task<NoteDetail> VoidAsync(Guid id, VoidNoteInput input, CancellationToken ct)
    {
        var note = await RequireAsync(id, ct);
        note.Void(input.Reason, RequireUserId(), clock.UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(note, ct);
    }

    private bool MayEdit(Note note) =>
        !note.IsVoid && (note.AuthorUserId == currentUser.Id || Roles.CanEdit(currentUser.Role));

    private async Task<NoteContent> BuildContentAsync(
        DateTimeOffset occurredAt,
        string? text,
        Guid? categoryId,
        string? newCategoryName,
        int? lotNumber,
        Guid? residentId,
        CancellationToken ct)
    {
        Guid? lotId = null;
        if (lotNumber is { } number)
        {
            lotId = await FindLotIdAsync(number, ct)
                ?? throw new NotFoundException("lot.not_found", $"Lot {number} was not found.");
        }

        if (residentId is { } rid && !await runner.AnyAsync(residents.Query().Where(r => r.Id == rid), ct))
        {
            throw new NotFoundException("resident.not_found", "Resident not found.");
        }

        var category = await ResolveCategoryAsync(categoryId, newCategoryName, ct);
        return new NoteContent(occurredAt, lotId, residentId, category, text ?? "");
    }

    private async Task<Guid> ResolveCategoryAsync(Guid? categoryId, string? newCategoryName, CancellationToken ct)
    {
        if ((categoryId is null) == string.IsNullOrWhiteSpace(newCategoryName))
        {
            throw new ValidationException("category.required", "Choose a category or give a new category name.");
        }

        if (categoryId is { } id)
        {
            var category = await categories.GetAsync(id, ct)
                ?? throw new NotFoundException("category.not_found", "Category not found.");
            return category.IsActive
                ? category.Id
                : throw new ValidationException("category.hidden", "This category is hidden; choose another one.");
        }

        return (await NoteCategoryService.FindOrAddAsync(categories, runner, newCategoryName, ct)).Id;
    }

    private async Task<Guid?> FindLotIdAsync(int number, CancellationToken ct) =>
        (await runner.ToListAsync(lots.Query().Where(l => l.Number == number).Select(l => l.Id), ct))
            .Cast<Guid?>()
            .FirstOrDefault();

    private async Task<Note> RequireAsync(Guid id, CancellationToken ct) =>
        await notes.GetAsync(id, ct) ?? throw new NotFoundException("note.not_found", "Note not found.");

    private string RequireUserId() =>
        currentUser.Id ?? throw new InvalidOperationException("No logged-in user.");

    private static string Preview(string text)
    {
        var firstLine = text.Split('\n', 2)[0].Trim();
        return firstLine.Length <= PreviewLength ? firstLine : firstLine[..PreviewLength] + "…";
    }

    private async Task<NoteDetail> ToDetailAsync(Note n, CancellationToken ct)
    {
        var names = await LoadNamesAsync([n], ct);
        UserRef? Ref(string? userId) => userId is null ? null : names.User(userId);

        return new NoteDetail(
            n.Id,
            n.OccurredAt,
            n.CreatedAt,
            n.LotId is { } l ? names.LotNumbers.GetValueOrDefault(l) : null,
            n.ResidentId is { } r ? names.Resident(r) : null,
            new CategoryRef(n.CategoryId, names.Categories.GetValueOrDefault(n.CategoryId, "?")),
            n.Text,
            n.Status,
            names.User(n.AuthorUserId),
            n.EditedAt,
            Ref(n.EditedByUserId),
            n.VoidedAt,
            Ref(n.VoidedByUserId),
            n.VoidReason,
            n.FollowUps
                .OrderBy(f => f.CreatedAt)
                .Select(f => new FollowUpDto(f.Id, f.CreatedAt, names.User(f.AuthorUserId), f.Text, f.OldStatus, f.NewStatus))
                .ToList(),
            MayEdit(n),
            !n.IsVoid && Roles.CanEdit(currentUser.Role));
    }

    /// <summary>Looks up lot numbers, resident and category names and user names for a set of notes.</summary>
    private async Task<NameLookup> LoadNamesAsync(IReadOnlyCollection<Note> list, CancellationToken ct)
    {
        var lotIds = list.Where(n => n.LotId != null).Select(n => n.LotId!.Value).Distinct().ToList();
        var residentIds = list.Where(n => n.ResidentId != null).Select(n => n.ResidentId!.Value).Distinct().ToList();
        var categoryIds = list.Select(n => n.CategoryId).Distinct().ToList();
        var userIds = list
            .SelectMany(n => new[] { n.AuthorUserId, n.EditedByUserId, n.VoidedByUserId }
                .Concat(n.FollowUps.Select(f => f.AuthorUserId)))
            .OfType<string>()
            .Distinct()
            .ToList();

        var lotNumbers = lotIds.Count == 0
            ? []
            : (await runner.ToListAsync(lots.Query().Where(l => lotIds.Contains(l.Id)).Select(l => new { l.Id, l.Number }), ct))
                .ToDictionary(x => x.Id, x => (int?)x.Number);
        var residentNames = residentIds.Count == 0
            ? []
            : (await runner.ToListAsync(residents.Query().Where(r => residentIds.Contains(r.Id)), ct))
                .ToDictionary(r => r.Id, r => new ResidentSummary(r.Id, r.FirstName, r.LastName));
        var categoryNames = (await runner.ToListAsync(
                categories.Query().Where(c => categoryIds.Contains(c.Id)).Select(c => new { c.Id, c.Name }), ct))
            .ToDictionary(x => x.Id, x => x.Name);
        var userNames = await identity.GetDisplayNamesAsync(userIds, ct);

        return new NameLookup(lotNumbers, residentNames, categoryNames, userNames);
    }

    private sealed record NameLookup(
        Dictionary<Guid, int?> LotNumbers,
        Dictionary<Guid, ResidentSummary> Residents,
        Dictionary<Guid, string> Categories,
        IReadOnlyDictionary<string, string> Users)
    {
        public ResidentSummary Resident(Guid id) => Residents.GetValueOrDefault(id) ?? new ResidentSummary(id, "?", "?");

        public UserRef User(string id) => new(id, Users.GetValueOrDefault(id) ?? "?");
    }
}
