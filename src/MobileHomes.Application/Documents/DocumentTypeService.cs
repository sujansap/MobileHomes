using MobileHomes.Application.Common;
using MobileHomes.Domain.Documents;

namespace MobileHomes.Application.Documents;

public sealed class DocumentTypeService(IDocumentTypeRepository types, IQueryRunner runner, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<DocumentTypeDto>> ListAsync(bool includeHidden, CancellationToken ct)
    {
        var query = types.Query();
        if (!includeHidden)
        {
            query = query.Where(t => t.IsActive);
        }

        var list = await runner.ToListAsync(query.OrderBy(t => t.Name), ct);
        return list.Select(ToDto).ToList();
    }

    /// <summary>
    /// Returns the type with this name (case-insensitive) or creates it. The confidential
    /// flag is applied to a new type only; an existing one keeps its own.
    /// </summary>
    public async Task<DocumentTypeDto> CreateAsync(CreateDocumentTypeInput input, CancellationToken ct)
    {
        var (type, isNew) = await FindOrAddAsync(types, runner, input.Name, ct);
        if (isNew)
        {
            type.SetConfidential(input.IsConfidential);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(type);
    }

    public async Task<DocumentTypeDto> UpdateAsync(Guid id, UpdateDocumentTypeInput input, CancellationToken ct)
    {
        var type = await types.GetAsync(id, ct)
            ?? throw new NotFoundException("document_type.not_found", "Document type not found.");

        var normalized = DocumentType.Normalize(input.Name ?? "");
        if (normalized != type.NormalizedName
            && await runner.AnyAsync(types.Query().Where(t => t.NormalizedName == normalized && t.Id != id), ct))
        {
            throw new ConflictException("document_type.name_taken", "Another document type already has this name.");
        }

        type.Rename(input.Name ?? "");
        if (input.IsActive)
        {
            type.Show();
        }
        else
        {
            type.Hide();
        }

        type.SetConfidential(input.IsConfidential);
        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(type);
    }

    /// <summary>
    /// Finds a type by name (case-insensitive) or adds a new one to the repository
    /// (saved with the caller's unit of work). A hidden type with the name is shown again.
    /// </summary>
    internal static async Task<(DocumentType Type, bool IsNew)> FindOrAddAsync(
        IDocumentTypeRepository types, IQueryRunner runner, string? name, CancellationToken ct)
    {
        var candidate = new DocumentType(name ?? ""); // validates the name
        var existingId = (await runner.ToListAsync(
            types.Query().Where(t => t.NormalizedName == candidate.NormalizedName).Select(t => t.Id), ct))
            .Cast<Guid?>()
            .FirstOrDefault();

        if (existingId is { } id)
        {
            var existing = (await types.GetAsync(id, ct))!;
            existing.Show();
            return (existing, false);
        }

        types.Add(candidate);
        return (candidate, true);
    }

    internal static DocumentTypeDto ToDto(DocumentType t) => new(t.Id, t.Name, t.IsActive, t.IsConfidential);
}
