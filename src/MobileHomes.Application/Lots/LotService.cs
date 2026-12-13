using MobileHomes.Application.Common;
using MobileHomes.Application.Residents;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Application.Lots;

public sealed class LotService(
    ILotRepository lots,
    IResidentRepository residents,
    INoteRepository notes,
    IDocumentRepository documents,
    IQueryRunner runner,
    IUnitOfWork unitOfWork)
{
    public const int MaxRangeSize = 2000;

    public async Task<PagedResult<LotListItem>> SearchAsync(LotQuery q, CancellationToken ct)
    {
        var page = Paging.NormalizePage(q.Page);
        var query = lots.Query();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            if (int.TryParse(term, out var number))
            {
                query = query.Where(l => l.Number == number);
            }
            else
            {
                var residentIds = await runner.ToListAsync(
                    ResidentService.Filter(residents.Query(), term).Select(r => r.Id), ct);
                query = query.Where(l => l.Occupancies.Any(o =>
                    o.EndDate == null && o.Residents.Any(r => residentIds.Contains(r.ResidentId))));
            }
        }

        query = q.Status switch
        {
            LotStatus.Occupied => query.Where(l => l.Occupancies.Any(o => o.EndDate == null)),
            LotStatus.Empty => query.Where(l => !l.Occupancies.Any(o => o.EndDate == null)),
            _ => query,
        };

        if (q.Tenure is { } tenure)
        {
            query = query.Where(l => l.Occupancies.Any(o => o.EndDate == null && o.GroundTenure == tenure));
        }

        var total = await runner.CountAsync(query, ct);
        var pageItems = await runner.ToListAsync(query.OrderBy(l => l.Number).PageOf(page), ct);
        var names = await LoadResidentsAsync(
            pageItems.SelectMany(l => l.CurrentOccupancy?.ResidentIds ?? []), ct);

        var items = pageItems.Select(l =>
        {
            var current = l.CurrentOccupancy;
            return new LotListItem(
                l.Number,
                current is null ? LotStatus.Empty : LotStatus.Occupied,
                current?.GroundTenure,
                current?.ResidentIds.Select(id => names.TryGetValue(id, out var r) ? r.FullName : "?").ToList() ?? []);
        }).ToList();

        return new PagedResult<LotListItem>(items, total, page, Paging.PageSize);
    }

    public async Task<LotDetail> GetAsync(int number, CancellationToken ct) =>
        await ToDetailAsync(await RequireAsync(number, ct), ct);

    public async Task<LotDetail> CreateAsync(CreateLotInput input, CancellationToken ct)
    {
        var lot = new Lot(input.Number);
        if (await runner.AnyAsync(lots.Query().Where(l => l.Number == input.Number), ct))
        {
            throw new ConflictException("lot.number_taken", $"Lot {input.Number} already exists.");
        }

        lots.Add(lot);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(lot, ct);
    }

    public async Task<CreateLotRangeResult> CreateRangeAsync(CreateLotRangeInput input, CancellationToken ct)
    {
        if (input.From < 1 || input.To < input.From)
        {
            throw new ValidationException("lot.range_invalid", "The range must start at 1 or higher and end at or after its start.");
        }

        if (input.To - input.From + 1 > MaxRangeSize)
        {
            throw new ValidationException("lot.range_too_large", $"A range can contain at most {MaxRangeSize} lots.");
        }

        var existing = (await runner.ToListAsync(
            lots.Query().Where(l => l.Number >= input.From && l.Number <= input.To).Select(l => l.Number), ct))
            .ToHashSet();

        var created = 0;
        for (var n = input.From; n <= input.To; n++)
        {
            if (!existing.Contains(n))
            {
                lots.Add(new Lot(n));
                created++;
            }
        }

        if (created > 0)
        {
            await unitOfWork.SaveChangesAsync(ct);
        }

        return new CreateLotRangeResult(created, existing.Count);
    }

    public async Task DeleteAsync(int number, CancellationToken ct)
    {
        var lot = await RequireAsync(number, ct);
        if (lot.HasHistory)
        {
            throw new ConflictException("lot.has_history", $"Lot {number} has occupancy history and cannot be deleted.");
        }

        if (await runner.AnyAsync(notes.Query().Where(n => n.LotId == lot.Id), ct))
        {
            throw new ConflictException("lot.has_notes", $"Lot {number} has notes and cannot be deleted.");
        }

        if (await runner.AnyAsync(documents.Query().Where(d => d.LotId == lot.Id), ct))
        {
            throw new ConflictException("lot.has_documents", $"Lot {number} has documents and cannot be deleted.");
        }

        lots.Remove(lot);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<LotDetail> StartOccupancyAsync(int number, NewOccupancyInput input, CancellationToken ct)
    {
        RequireKnownTenure(input.GroundTenure);
        var lot = await RequireAsync(number, ct);

        var existingIds = (input.ResidentIds ?? []).ToList();
        await EnsureResidentsExistAsync(existingIds, ct);

        var newResidents = (input.NewResidents ?? []).Select(ResidentMapping.Create).ToList();
        lot.StartOccupancy(input.StartDate, input.GroundTenure, existingIds.Concat(newResidents.Select(r => r.Id)));

        foreach (var resident in newResidents)
        {
            residents.Add(resident);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(lot, ct);
    }

    public async Task<LotDetail> EndOccupancyAsync(int number, EndOccupancyInput input, CancellationToken ct)
    {
        var lot = await RequireAsync(number, ct);
        lot.EndOccupancy(input.EndDate);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(lot, ct);
    }

    public async Task<LotDetail> ChangeTenureAsync(int number, ChangeTenureInput input, CancellationToken ct)
    {
        RequireKnownTenure(input.GroundTenure);
        var lot = await RequireAsync(number, ct);
        lot.ChangeTenure(input.GroundTenure);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(lot, ct);
    }

    public async Task<LotDetail> AddResidentAsync(int number, AddResidentInput input, CancellationToken ct)
    {
        var lot = await RequireAsync(number, ct);

        if ((input.ResidentId is null) == (input.NewResident is null))
        {
            throw new ValidationException("occupancy.add_resident_input", "Give either an existing resident or a new one.");
        }

        if (input.ResidentId is { } existingId)
        {
            await EnsureResidentsExistAsync([existingId], ct);
            lot.AddResident(existingId);
        }
        else
        {
            var resident = ResidentMapping.Create(input.NewResident!);
            lot.AddResident(resident.Id);
            residents.Add(resident);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(lot, ct);
    }

    public async Task<LotDetail> RemoveResidentAsync(int number, Guid residentId, CancellationToken ct)
    {
        var lot = await RequireAsync(number, ct);
        lot.RemoveResident(residentId);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToDetailAsync(lot, ct);
    }

    /// <summary>Only the import may leave the ground unknown; a person has to choose.</summary>
    private static void RequireKnownTenure(GroundTenure tenure)
    {
        if (tenure == GroundTenure.Unknown)
        {
            throw new ValidationException("occupancy.tenure_required", "Choose whether the ground is owned or rented.");
        }
    }

    private async Task<Lot> RequireAsync(int number, CancellationToken ct) =>
        await lots.GetByNumberAsync(number, ct)
        ?? throw new NotFoundException("lot.not_found", $"Lot {number} was not found.");

    private async Task EnsureResidentsExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
        {
            return;
        }

        var found = await runner.ToListAsync(
            residents.Query().Where(r => ids.Contains(r.Id)).Select(r => r.Id), ct);
        if (ids.Except(found).Any())
        {
            throw new NotFoundException("resident.not_found", "One or more residents were not found.");
        }
    }

    private async Task<Dictionary<Guid, Resident>> LoadResidentsAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return [];
        }

        var list = await runner.ToListAsync(residents.Query().Where(r => idList.Contains(r.Id)), ct);
        return list.ToDictionary(r => r.Id);
    }

    private async Task<LotDetail> ToDetailAsync(Lot lot, CancellationToken ct)
    {
        var names = await LoadResidentsAsync(lot.Occupancies.SelectMany(o => o.ResidentIds), ct);

        OccupancyDto ToDto(Occupancy o) => new(
            o.Id,
            o.StartDate,
            o.EndDate,
            o.GroundTenure,
            o.ResidentIds
                .Select(id => names.TryGetValue(id, out var r)
                    ? new ResidentSummary(r.Id, r.FirstName, r.LastName)
                    : new ResidentSummary(id, "?", "?"))
                .ToList());

        var current = lot.CurrentOccupancy;
        return new LotDetail(
            lot.Number,
            current is null ? LotStatus.Empty : LotStatus.Occupied,
            current is null ? null : ToDto(current),
            lot.Occupancies
                .Where(o => !o.IsCurrent)
                .OrderByDescending(o => o.StartDate)
                .ThenByDescending(o => o.EndDate)
                .Select(ToDto)
                .ToList());
    }
}
