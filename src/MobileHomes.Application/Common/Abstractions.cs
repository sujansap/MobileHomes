using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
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

public interface INoteRepository
{
    /// <summary>Queryable for reads (follow-ups included); run it with <see cref="IQueryRunner"/>.</summary>
    IQueryable<Note> Query();

    Task<Note?> GetAsync(Guid id, CancellationToken ct);

    void Add(Note note);
}

public interface INoteCategoryRepository
{
    IQueryable<NoteCategory> Query();

    Task<NoteCategory?> GetAsync(Guid id, CancellationToken ct);

    void Add(NoteCategory category);
}

/// <summary>Current time; replaced in tests.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IUnitOfWork
{
    /// <summary>Saves all changes. Throws <see cref="ConflictException"/> on a unique-constraint violation.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
