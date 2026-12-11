using MobileHomes.Domain.Common;

namespace MobileHomes.Domain.Lots;

/// <summary>
/// A lot (standplaats) in the park. Its number is also the mobile home number.
/// Aggregate root for the lot's occupancy history: at most one occupancy is current.
/// </summary>
public sealed class Lot
{
    private readonly List<Occupancy> _occupancies = [];

    private Lot() { }

    public Lot(int number)
    {
        if (number <= 0)
        {
            throw new DomainException("lot.number_invalid", "A lot number must be greater than zero.");
        }

        Id = Guid.CreateVersion7();
        Number = number;
    }

    public Guid Id { get; private set; }
    public int Number { get; private set; }
    public IReadOnlyCollection<Occupancy> Occupancies => _occupancies;
    public Occupancy? CurrentOccupancy => _occupancies.SingleOrDefault(o => o.IsCurrent);
    public bool IsEmpty => CurrentOccupancy is null;
    public bool HasHistory => _occupancies.Count > 0;

    /// <summary>
    /// Registers new occupants. If the lot is occupied, the current occupancy ends on
    /// <paramref name="startDate"/>.
    /// </summary>
    public Occupancy StartOccupancy(DateOnly startDate, GroundTenure groundTenure, IEnumerable<Guid> residentIds)
    {
        var ids = residentIds.ToList();
        if (ids.Count == 0)
        {
            throw new DomainException("occupancy.no_residents", "An occupancy needs at least one resident.");
        }

        if (ids.Distinct().Count() != ids.Count)
        {
            throw new DomainException("occupancy.duplicate_resident", "A resident can be added only once.");
        }

        var current = CurrentOccupancy;
        if (current is not null)
        {
            if (startDate < current.StartDate)
            {
                throw new DomainException(
                    "occupancy.start_before_current",
                    "The start date is before the start of the current occupancy.");
            }

            current.End(startDate);
        }
        else
        {
            var lastEnd = _occupancies.Max(o => o.EndDate);
            if (lastEnd is not null && startDate < lastEnd)
            {
                throw new DomainException(
                    "occupancy.start_before_previous_end",
                    "The start date is before the end of the previous occupancy.");
            }
        }

        var occupancy = new Occupancy(startDate, groundTenure);
        foreach (var id in ids)
        {
            occupancy.AddResident(id);
        }

        _occupancies.Add(occupancy);
        return occupancy;
    }

    /// <summary>Ends the current occupancy; the lot becomes empty.</summary>
    public void EndOccupancy(DateOnly endDate)
    {
        var current = RequireCurrent();
        if (endDate < current.StartDate)
        {
            throw new DomainException("occupancy.end_before_start", "The end date is before the start date.");
        }

        current.End(endDate);
    }

    public void ChangeTenure(GroundTenure groundTenure) => RequireCurrent().ChangeTenure(groundTenure);

    public void AddResident(Guid residentId)
    {
        var current = RequireCurrent();
        if (current.HasResident(residentId))
        {
            throw new DomainException("occupancy.duplicate_resident", "A resident can be added only once.");
        }

        current.AddResident(residentId);
    }

    public void RemoveResident(Guid residentId)
    {
        var current = RequireCurrent();
        if (!current.HasResident(residentId))
        {
            throw new DomainException("occupancy.resident_not_found", "The resident is not on this lot.");
        }

        if (current.Residents.Count == 1)
        {
            throw new DomainException(
                "occupancy.last_resident",
                "The last resident cannot be removed; end the occupancy instead.");
        }

        current.RemoveResident(residentId);
    }

    private Occupancy RequireCurrent() =>
        CurrentOccupancy ?? throw new DomainException("lot.empty", "The lot has no current occupancy.");
}
