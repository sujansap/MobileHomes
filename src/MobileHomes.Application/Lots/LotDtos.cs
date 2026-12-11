using MobileHomes.Application.Residents;
using MobileHomes.Domain.Lots;

namespace MobileHomes.Application.Lots;

public enum LotStatus
{
    Occupied,
    Empty,
}

public sealed record LotQuery(string? Search = null, LotStatus? Status = null, GroundTenure? Tenure = null, int? Page = null);

public sealed record LotListItem(int Number, LotStatus Status, GroundTenure? GroundTenure, IReadOnlyList<string> ResidentNames);

public sealed record OccupancyDto(
    Guid Id,
    DateOnly StartDate,
    DateOnly? EndDate,
    GroundTenure GroundTenure,
    IReadOnlyList<ResidentSummary> Residents);

public sealed record LotDetail(int Number, LotStatus Status, OccupancyDto? CurrentOccupancy, IReadOnlyList<OccupancyDto> History);

public sealed record CreateLotInput(int Number);

public sealed record CreateLotRangeInput(int From, int To);

public sealed record CreateLotRangeResult(int Created, int Skipped);

public sealed record NewOccupancyInput(
    DateOnly StartDate,
    GroundTenure GroundTenure,
    IReadOnlyList<Guid>? ResidentIds = null,
    IReadOnlyList<ResidentInput>? NewResidents = null);

public sealed record EndOccupancyInput(DateOnly EndDate);

public sealed record ChangeTenureInput(GroundTenure GroundTenure);

/// <summary>Either an existing resident (<see cref="ResidentId"/>) or a new one.</summary>
public sealed record AddResidentInput(Guid? ResidentId = null, ResidentInput? NewResident = null);
