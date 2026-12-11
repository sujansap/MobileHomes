using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Application.Common;

/// <summary>Lots, with their occupancy history always loaded.</summary>
public interface ILotRepository
{
    /// <summary>Queryable for reads; run it with <see cref="IQueryRunner"/>.</summary>
    IQueryable<Lot> Query();

    Task<Lot?> GetByNumberAsync(int number, CancellationToken ct);

    void Add(Lot lot);

    void Remove(Lot lot);
}

public interface IResidentRepository
{
    /// <summary>Queryable for reads; run it with <see cref="IQueryRunner"/>.</summary>
    IQueryable<Resident> Query();

    Task<Resident?> GetAsync(Guid id, CancellationToken ct);

    void Add(Resident resident);
}

/// <summary>
/// Executes queries asynchronously, so Application does not depend on EF Core.
/// </summary>
public interface IQueryRunner
{
    Task<List<T>> ToListAsync<T>(IQueryable<T> query, CancellationToken ct);

    Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken ct);

    Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken ct);
}

public interface IUnitOfWork
{
    /// <summary>Saves all changes. Throws <see cref="ConflictException"/> on a unique-constraint violation.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
