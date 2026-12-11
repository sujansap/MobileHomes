namespace MobileHomes.Domain.Lots;

/// <summary>
/// A period in which one or more residents occupy a lot. Owned by <see cref="Lot"/>;
/// change it only through the lot.
/// </summary>
public sealed class Occupancy
{
    private readonly List<OccupancyResident> _residents = [];

    private Occupancy() { }

    internal Occupancy(DateOnly startDate, GroundTenure groundTenure)
    {
        Id = Guid.CreateVersion7();
        StartDate = startDate;
        GroundTenure = groundTenure;
    }

    public Guid Id { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public GroundTenure GroundTenure { get; private set; }
    public IReadOnlyCollection<OccupancyResident> Residents => _residents;
    public IEnumerable<Guid> ResidentIds => _residents.Select(r => r.ResidentId);
    public bool IsCurrent => EndDate is null;

    internal bool HasResident(Guid residentId) => _residents.Any(r => r.ResidentId == residentId);

    internal void AddResident(Guid residentId) => _residents.Add(new OccupancyResident(residentId));

    internal void RemoveResident(Guid residentId) =>
        _residents.RemoveAll(r => r.ResidentId == residentId);

    internal void End(DateOnly endDate) => EndDate = endDate;

    internal void ChangeTenure(GroundTenure groundTenure) => GroundTenure = groundTenure;
}

/// <summary>Link between an occupancy and a resident (the resident is its own aggregate).</summary>
public sealed class OccupancyResident
{
    private OccupancyResident() { }

    internal OccupancyResident(Guid residentId) => ResidentId = residentId;

    public Guid ResidentId { get; private set; }
}
