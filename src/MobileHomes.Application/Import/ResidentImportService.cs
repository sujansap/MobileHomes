using MobileHomes.Application.Common;
using MobileHomes.Application.Residents;
using MobileHomes.Domain.Lots;

namespace MobileHomes.Application.Import;

/// <summary>
/// One-off import of the resident spreadsheet: creates residents and puts them on their
/// lots as current occupants. Occupied lots are never changed, so importing the same
/// file twice adds nothing.
/// </summary>
public sealed class ResidentImportService(
    ILotRepository lots,
    IResidentRepository residents,
    IQueryRunner runner,
    IUnitOfWork unitOfWork)
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    /// <summary>Checks the file and reports what an import would do. Saves nothing.</summary>
    public async Task<ImportResult> PreviewAsync(byte[] file, DateOnly startDate, CancellationToken ct) =>
        (await PlanAsync(file, startDate, ct)).Result;

    /// <summary>Runs the same checks as the preview, then saves everything in one transaction.</summary>
    public async Task<ImportResult> ImportAsync(byte[] file, DateOnly startDate, CancellationToken ct)
    {
        var plan = await PlanAsync(file, startDate, ct);
        foreach (var (number, isNew, people) in plan.Lots)
        {
            Lot lot;
            if (isNew)
            {
                lot = new Lot(number);
                lots.Add(lot);
            }
            else
            {
                lot = await lots.GetByNumberAsync(number, ct)
                    ?? throw new ConflictException("import.changed", $"Lot {number} was deleted during the import.");
                if (!lot.IsEmpty)
                {
                    // StartOccupancy would end the current occupancy; an import must never do that.
                    throw new ConflictException("import.changed", $"Lot {number} got occupants during the import.");
                }
            }

            var newResidents = people.Select(ResidentMapping.Create).ToList();
            lot.StartOccupancy(startDate, GroundTenure.Unknown, newResidents.Select(r => r.Id));
            foreach (var resident in newResidents)
            {
                residents.Add(resident);
            }
        }

        if (plan.Lots.Count > 0)
        {
            await unitOfWork.SaveChangesAsync(ct);
        }

        return plan.Result;
    }

    private async Task<ImportPlan> PlanAsync(byte[] file, DateOnly startDate, CancellationToken ct)
    {
        if (file.Length == 0)
        {
            throw new ValidationException("import.file_required", "Choose a file.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new ValidationException("import.file_too_large", "The file is too large.");
        }

        var sheet = new ResidentSheet(CsvReader.Parse(CsvReader.Decode(file)));
        var existing = (await runner.ToListAsync(lots.Query(), ct)).ToDictionary(l => l.Number);

        var planned = new List<PlannedLot>();
        var skipped = new List<ImportSkippedLot>();
        foreach (var group in sheet.People.Where(p => p.LotNumber is not null).GroupBy(p => p.LotNumber!.Value).OrderBy(g => g.Key))
        {
            var lot = existing.GetValueOrDefault(group.Key);
            var reason =
                lot is { IsEmpty: false } ? "import.lot_occupied"
                : group.Any(p => p.Input is null) ? "import.lot_has_errors"
                : lot?.Occupancies.Any(o => o.EndDate > startDate) == true ? "occupancy.start_before_previous_end"
                : null;

            if (reason is null)
            {
                planned.Add(new PlannedLot(group.Key, lot is null, group.Select(p => p.Input!).ToList()));
            }
            else
            {
                skipped.Add(new ImportSkippedLot(group.Key, reason));
            }
        }

        var billing = sheet.People
            .GroupBy(p => p.BillingText, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ImportBillingValue(g.Key, ResidentSheet.ToBilling(g.Key), g.Count()))
            .OrderByDescending(b => b.Count)
            .ToList();
        var repeated = sheet.People
            .Where(p => p.Name.Length > 0)
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .Order()
            .ToList();

        return new ImportPlan(planned, new ImportResult(
            planned.Sum(l => l.People.Count),
            planned.Count,
            planned.Count(l => l.IsNew),
            sheet.Errors,
            skipped,
            billing,
            repeated,
            sheet.IgnoredColumns));
    }

    private sealed record PlannedLot(int Number, bool IsNew, IReadOnlyList<ResidentInput> People);

    private sealed record ImportPlan(IReadOnlyList<PlannedLot> Lots, ImportResult Result);
}
