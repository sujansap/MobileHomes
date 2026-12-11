using MobileHomes.Application.Common;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Application.Residents;

public sealed class ResidentService(
    IResidentRepository residents,
    ILotRepository lots,
    IQueryRunner runner,
    IUnitOfWork unitOfWork)
{
    public async Task<PagedResult<ResidentListItem>> SearchAsync(string? search, int? page, CancellationToken ct)
    {
        var pageNumber = Paging.NormalizePage(page);
        var query = Filter(residents.Query(), search);

        var total = await runner.CountAsync(query, ct);
        var items = await runner.ToListAsync(
            query.OrderBy(r => r.LastName).ThenBy(r => r.FirstName).ThenBy(r => r.Id).PageOf(pageNumber),
            ct);

        return new PagedResult<ResidentListItem>(
            items.Select(r => new ResidentListItem(
                r.Id,
                r.FirstName,
                r.LastName,
                r.Email,
                r.PhoneNumbers.FirstOrDefault()?.Number,
                r.Address.City)).ToList(),
            total,
            pageNumber,
            Paging.PageSize);
    }

    public async Task<ResidentDetail> GetAsync(Guid id, CancellationToken ct)
    {
        var resident = await RequireAsync(id, ct);
        var linkedLots = await runner.ToListAsync(
            lots.Query().Where(l => l.Occupancies.Any(o => o.Residents.Any(r => r.ResidentId == id))),
            ct);

        var lotDtos = linkedLots
            .SelectMany(l => l.Occupancies
                .Where(o => o.ResidentIds.Contains(id))
                .Select(o => new ResidentLotDto(l.Number, o.StartDate, o.EndDate, o.GroundTenure)))
            .OrderBy(x => x.EndDate is null ? 0 : 1)
            .ThenByDescending(x => x.StartDate)
            .ToList();

        return ToDetail(resident, lotDtos);
    }

    public async Task<ResidentDetail> CreateAsync(ResidentInput input, CancellationToken ct)
    {
        var resident = ResidentMapping.Create(input);
        residents.Add(resident);
        await unitOfWork.SaveChangesAsync(ct);
        return ToDetail(resident, []);
    }

    public async Task<ResidentDetail> UpdateAsync(Guid id, ResidentInput input, CancellationToken ct)
    {
        var resident = await RequireAsync(id, ct);
        ResidentMapping.Apply(resident, input);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    /// <summary>Case-insensitive search on name, email and phone number.</summary>
    internal static IQueryable<Resident> Filter(IQueryable<Resident> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var term = search.Trim().ToLower();
        return query.Where(r =>
            (r.FirstName + " " + r.LastName).ToLower().Contains(term)
            || (r.LastName + " " + r.FirstName).ToLower().Contains(term)
            || (r.Email != null && r.Email.ToLower().Contains(term))
            || r.PhoneNumbers.Any(p => p.Number.Contains(term)));
    }

    private async Task<Resident> RequireAsync(Guid id, CancellationToken ct) =>
        await residents.GetAsync(id, ct)
        ?? throw new NotFoundException("resident.not_found", $"Resident {id} was not found.");

    private static ResidentDetail ToDetail(Resident r, IReadOnlyList<ResidentLotDto> lotDtos) => new(
        r.Id,
        r.FirstName,
        r.LastName,
        r.Email,
        r.PhoneNumbers.Select(p => new PhoneNumberDto(p.Number, p.Label)).ToList(),
        new AddressDto(r.Address.Street, r.Address.HouseNumber, r.Address.PostalCode, r.Address.City, r.Address.Country),
        r.PreferredLanguage,
        r.BillingPreference,
        r.Remarks,
        lotDtos);
}

internal static class ResidentMapping
{
    public static Resident Create(ResidentInput input)
    {
        var resident = new Resident(input.FirstName, input.LastName);
        ApplyDetails(resident, input);
        return resident;
    }

    public static void Apply(Resident resident, ResidentInput input)
    {
        resident.Rename(input.FirstName, input.LastName);
        ApplyDetails(resident, input);
    }

    private static void ApplyDetails(Resident resident, ResidentInput input)
    {
        resident.ChangeEmail(input.Email);
        resident.ReplacePhoneNumbers(
            (input.PhoneNumbers ?? [])
                .Where(p => !string.IsNullOrWhiteSpace(p.Number))
                .Select(p => new PhoneNumber(p.Number, p.Label)));
        var a = input.Address;
        resident.ChangeAddress(a is null
            ? Address.Empty
            : new Address(a.Street, a.HouseNumber, a.PostalCode, a.City, a.Country));
        resident.ChangePreferences(input.PreferredLanguage, input.BillingPreference);
        resident.ChangeRemarks(input.Remarks);
    }
}
