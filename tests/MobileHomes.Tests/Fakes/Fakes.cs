using MobileHomes.Application.Common;
using MobileHomes.Application.Demo;
using MobileHomes.Application.Documents;
using MobileHomes.Application.Import;
using MobileHomes.Application.Lots;
using MobileHomes.Application.Notes;
using MobileHomes.Application.Residents;
using MobileHomes.Domain.Documents;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Tests.Fakes;

internal sealed class FakeLotRepository : ILotRepository
{
    public List<Lot> Items { get; } = [];

    public IQueryable<Lot> Query() => Items.AsQueryable();

    public Task<Lot?> GetByNumberAsync(int number, CancellationToken ct) =>
        Task.FromResult(Items.SingleOrDefault(l => l.Number == number));

    public void Add(Lot lot) => Items.Add(lot);

    public void Remove(Lot lot) => Items.Remove(lot);
}

internal sealed class FakeResidentRepository : IResidentRepository
{
    public List<Resident> Items { get; } = [];

    public IQueryable<Resident> Query() => Items.AsQueryable();

    public Task<Resident?> GetAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Items.SingleOrDefault(r => r.Id == id));

    public void Add(Resident resident) => Items.Add(resident);
}

internal sealed class FakeNoteRepository : INoteRepository
{
    public List<Note> Items { get; } = [];

    public IQueryable<Note> Query() => Items.AsQueryable();

    public Task<Note?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.SingleOrDefault(n => n.Id == id));

    public void Add(Note note) => Items.Add(note);
}

internal sealed class FakeNoteCategoryRepository : INoteCategoryRepository
{
    public List<NoteCategory> Items { get; } = [];

    public IQueryable<NoteCategory> Query() => Items.AsQueryable();

    public Task<NoteCategory?> GetAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Items.SingleOrDefault(c => c.Id == id));

    public void Add(NoteCategory category) => Items.Add(category);
}

internal sealed class FakeDocumentRepository : IDocumentRepository
{
    public List<Document> Items { get; } = [];

    public IQueryable<Document> Query() => Items.AsQueryable();

    public Task<Document?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.SingleOrDefault(d => d.Id == id));

    public void Add(Document document) => Items.Add(document);

    public void Remove(Document document) => Items.Remove(document);
}

internal sealed class FakeDocumentTypeRepository : IDocumentTypeRepository
{
    public List<DocumentType> Items { get; } = [];

    public IQueryable<DocumentType> Query() => Items.AsQueryable();

    public Task<DocumentType?> GetAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Items.SingleOrDefault(t => t.Id == id));

    public void Add(DocumentType type) => Items.Add(type);
}

internal sealed class FakeFileStorage : IFileStorage
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public async Task SaveAsync(string key, Stream content, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        Files[key] = buffer.ToArray();
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct) =>
        Task.FromResult<Stream?>(Files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null);

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        Files.Remove(key);
        return Task.CompletedTask;
    }
}

internal sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
}

internal sealed class FakeQueryRunner : IQueryRunner
{
    public Task<List<T>> ToListAsync<T>(IQueryable<T> query, CancellationToken ct) => Task.FromResult(query.ToList());

    public Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken ct) => Task.FromResult(query.Count());

    public Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken ct) => Task.FromResult(query.Any());
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    /// <summary>When set, the next save throws this exception (once).</summary>
    public Exception? FailNextSave { get; set; }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        if (FailNextSave is { } failure)
        {
            FailNextSave = null;
            throw failure;
        }

        SaveCount++;
        return Task.CompletedTask;
    }
}

/// <summary>All fakes wired together, with the services under test.</summary>
internal sealed class TestHarness
{
    public FakeLotRepository Lots { get; } = new();
    public FakeResidentRepository Residents { get; } = new();
    public FakeUnitOfWork UnitOfWork { get; } = new();
    public FakeNoteRepository Notes { get; } = new();
    public FakeNoteCategoryRepository Categories { get; } = new();
    public FakeIdentityService Identity { get; } = new();
    public FakeCurrentUser CurrentUser { get; } = new();
    public FakeClock Clock { get; } = new();
    public FakeDocumentRepository Documents { get; } = new();
    public FakeDocumentTypeRepository DocumentTypes { get; } = new();
    public FakeFileStorage Storage { get; } = new();
    public DocumentSettings DocumentSettings { get; set; } = DocumentSettings.FromMegabytes(1);
    private readonly FakeQueryRunner _runner = new();

    public LotService LotService => new(Lots, Residents, Notes, Documents, _runner, UnitOfWork);

    public DocumentService DocumentService =>
        new(Documents, DocumentTypes, Lots, Residents, _runner, UnitOfWork, Storage, CurrentUser, Identity, Clock, DocumentSettings);

    public DemoSeeder DemoSeeder =>
        new(Lots, Residents, Notes, Categories, Documents, DocumentTypes, Storage, Identity, UnitOfWork, Clock);

    public ResidentImportService ImportService => new(Lots, Residents, _runner, UnitOfWork);

    public DocumentTypeService DocumentTypeService => new(DocumentTypes, _runner, UnitOfWork);

    public DocumentType AddDocumentType(string name, bool confidential = false, bool active = true)
    {
        var type = new DocumentType(name);
        type.SetConfidential(confidential);
        if (!active)
        {
            type.Hide();
        }

        DocumentTypes.Items.Add(type);
        return type;
    }

    public NoteService NoteService =>
        new(Notes, Categories, Lots, Residents, _runner, UnitOfWork, CurrentUser, Identity, Clock);

    public NoteCategoryService NoteCategoryService => new(Categories, _runner, UnitOfWork);

    /// <summary>Adds a user and makes them the current user.</summary>
    public FakeIdentityService.User LogInAs(string role, string email)
    {
        var user = Identity.Add(role, email);
        CurrentUser.Id = user.Id;
        CurrentUser.Role = role;
        return user;
    }

    public NoteCategory AddCategory(string name, bool active = true)
    {
        var category = new NoteCategory(name);
        if (!active)
        {
            category.Hide();
        }

        Categories.Items.Add(category);
        return category;
    }

    public ResidentService ResidentService => new(Residents, Lots, _runner, UnitOfWork);

    public Resident AddResident(string first, string last, string? email = null, string? phone = null)
    {
        var resident = new Resident(first, last);
        resident.ChangeEmail(email);
        if (phone is not null)
        {
            resident.ReplacePhoneNumbers([new PhoneNumber(phone)]);
        }

        Residents.Items.Add(resident);
        return resident;
    }

    public Lot AddLot(int number, GroundTenure? tenure = null, params Resident[] residents)
    {
        var lot = new Lot(number);
        if (tenure is { } t)
        {
            lot.StartOccupancy(new DateOnly(2024, 1, 1), t, residents.Select(r => r.Id));
        }

        Lots.Items.Add(lot);
        return lot;
    }
}
