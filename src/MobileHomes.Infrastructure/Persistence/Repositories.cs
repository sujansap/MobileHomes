using Microsoft.EntityFrameworkCore;
using MobileHomes.Application.Common;
using MobileHomes.Domain.Documents;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
using MobileHomes.Domain.Residents;
using Npgsql;

namespace MobileHomes.Infrastructure.Persistence;

internal sealed class LotRepository(AppDbContext db) : ILotRepository
{
    // Occupancies and their residents are owned types, so EF always loads them with the lot.
    public IQueryable<Lot> Query() => db.Lots.AsNoTracking();

    public Task<Lot?> GetByNumberAsync(int number, CancellationToken ct) =>
        db.Lots.SingleOrDefaultAsync(l => l.Number == number, ct);

    public void Add(Lot lot) => db.Lots.Add(lot);

    public void Remove(Lot lot) => db.Lots.Remove(lot);
}

internal sealed class ResidentRepository(AppDbContext db) : IResidentRepository
{
    public IQueryable<Resident> Query() => db.Residents.AsNoTracking();

    public Task<Resident?> GetAsync(Guid id, CancellationToken ct) =>
        db.Residents.SingleOrDefaultAsync(r => r.Id == id, ct);

    public void Add(Resident resident) => db.Residents.Add(resident);
}

internal sealed class NoteRepository(AppDbContext db) : INoteRepository
{
    // Follow-ups are owned, so EF always loads them with the note.
    public IQueryable<Note> Query() => db.Notes.AsNoTracking();

    public Task<Note?> GetAsync(Guid id, CancellationToken ct) => db.Notes.SingleOrDefaultAsync(n => n.Id == id, ct);

    public void Add(Note note) => db.Notes.Add(note);
}

internal sealed class NoteCategoryRepository(AppDbContext db) : INoteCategoryRepository
{
    public IQueryable<NoteCategory> Query() => db.NoteCategories.AsNoTracking();

    public Task<NoteCategory?> GetAsync(Guid id, CancellationToken ct) =>
        db.NoteCategories.SingleOrDefaultAsync(c => c.Id == id, ct);

    public void Add(NoteCategory category) => db.NoteCategories.Add(category);
}

internal sealed class DocumentRepository(AppDbContext db) : IDocumentRepository
{
    public IQueryable<Document> Query() => db.Documents.AsNoTracking();

    public Task<Document?> GetAsync(Guid id, CancellationToken ct) => db.Documents.SingleOrDefaultAsync(d => d.Id == id, ct);

    public void Add(Document document) => db.Documents.Add(document);

    public void Remove(Document document) => db.Documents.Remove(document);
}

internal sealed class DocumentTypeRepository(AppDbContext db) : IDocumentTypeRepository
{
    public IQueryable<DocumentType> Query() => db.DocumentTypes.AsNoTracking();

    public Task<DocumentType?> GetAsync(Guid id, CancellationToken ct) =>
        db.DocumentTypes.SingleOrDefaultAsync(t => t.Id == id, ct);

    public void Add(DocumentType type) => db.DocumentTypes.Add(type);
}

internal sealed class SystemClock(TimeProvider time) : IClock
{
    public DateTimeOffset UtcNow => time.GetUtcNow();
}

internal sealed class EfQueryRunner : IQueryRunner
{
    public Task<List<T>> ToListAsync<T>(IQueryable<T> query, CancellationToken ct) =>
        EntityFrameworkQueryableExtensions.ToListAsync(query, ct);

    public Task<int> CountAsync<T>(IQueryable<T> query, CancellationToken ct) =>
        EntityFrameworkQueryableExtensions.CountAsync(query, ct);

    public Task<bool> AnyAsync<T>(IQueryable<T> query, CancellationToken ct) =>
        EntityFrameworkQueryableExtensions.AnyAsync(query, ct);
}

internal sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    private const string UniqueViolation = "23505";

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: UniqueViolation } pg)
        {
            throw new ConflictException(
                "conflict.unique",
                $"The change conflicts with existing data ({pg.ConstraintName}).");
        }
    }
}
