using MobileHomes.Application.Common;
using MobileHomes.Application.Lots;
using MobileHomes.Application.Residents;
using MobileHomes.Domain.Lots;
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

internal sealed class FakeQueryRunner : IQueryRunner
{
    public Task<List<T>> ToListAsync<T>(IQueryable<T> query, CancellationToken ct) => Task.FromResult(query.ToList());

    public Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken ct) => Task.FromResult(query.Count());

    public Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken ct) => Task.FromResult(query.Any());
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken ct)
    {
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
    private readonly FakeQueryRunner _runner = new();

    public LotService LotService => new(Lots, Residents, _runner, UnitOfWork);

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
