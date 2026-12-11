using MobileHomes.Application.Common;
using MobileHomes.Application.Notes;
using MobileHomes.Application.Residents;
using MobileHomes.Application.Users;
using MobileHomes.Domain.Documents;

namespace MobileHomes.Application.Documents;

/// <summary>
/// Documents filed on lots. Owner and Staff see everything; other roles do not see
/// documents of a confidential type at all (lists leave them out, direct access is "not found").
/// </summary>
public sealed class DocumentService(
    IDocumentRepository documents,
    IDocumentTypeRepository types,
    ILotRepository lots,
    IResidentRepository residents,
    IQueryRunner runner,
    IUnitOfWork unitOfWork,
    IFileStorage storage,
    ICurrentUser currentUser,
    IIdentityService identity,
    IClock clock,
    DocumentSettings settings)
{
    public async Task<IReadOnlyList<DocumentDto>> ListForLotAsync(int lotNumber, CancellationToken ct)
    {
        var lotId = await RequireLotIdAsync(lotNumber, ct);
        return await ListAsync(documents.Query().Where(d => d.LotId == lotId), ct);
    }

    public async Task<IReadOnlyList<DocumentDto>> ListForResidentAsync(Guid residentId, CancellationToken ct)
    {
        if (!await runner.AnyAsync(residents.Query().Where(r => r.Id == residentId), ct))
        {
            throw new NotFoundException("resident.not_found", "Resident not found.");
        }

        return await ListAsync(documents.Query().Where(d => d.ResidentId == residentId), ct);
    }

    public async Task<DocumentDto> UploadAsync(int lotNumber, UploadDocumentInput input, CancellationToken ct)
    {
        var userId = RequireUserId();
        if (input.SizeBytes <= 0)
        {
            throw new ValidationException("document.file_required", "Choose a file.");
        }

        if (input.SizeBytes > settings.MaxFileSizeBytes)
        {
            throw new ValidationException("document.file_too_large", "The file is too large.");
        }

        var content = input.Content.CanSeek ? input.Content : await BufferAsync(input.Content, ct);
        var header = new byte[FileTypes.HeaderLength];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        content.Position = 0;
        var contentType = FileTypes.Detect(header.AsSpan(0, read))
            ?? throw new ValidationException("document.file_type_not_allowed", "Only PDF, JPEG and PNG files are allowed.");

        var lotId = await RequireLotIdAsync(lotNumber, ct);
        var details = await BuildDetailsAsync(lotId, input.TypeId, input.NewTypeName, input.DocumentDate, input.Description, input.ResidentId, ct);
        var key = Guid.CreateVersion7().ToString("N");
        var document = Document.Create(details, new StoredFile(input.FileName ?? "", contentType, input.SizeBytes, key), userId, clock.UtcNow);

        // File first, then the record: a failure leaves at worst a stray file, never a record without a file.
        await storage.SaveAsync(key, content, ct);
        try
        {
            documents.Add(document);
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch
        {
            await storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }

        return (await ToDtosAsync([document], ct))[0];
    }

    public async Task<DocumentDto> UpdateAsync(Guid id, UpdateDocumentInput input, CancellationToken ct)
    {
        var document = await RequireAsync(id, ct);
        var lotId = await RequireLotIdAsync(input.LotNumber, ct);
        document.Update(await BuildDetailsAsync(
            lotId, input.TypeId, input.NewTypeName, input.DocumentDate, input.Description, input.ResidentId, ct));
        await unitOfWork.SaveChangesAsync(ct);
        return (await ToDtosAsync([document], ct))[0];
    }

    /// <summary>Removes the record, then the file (a failed file delete is logged by the storage).</summary>
    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var document = await RequireAsync(id, ct);
        documents.Remove(document);
        await unitOfWork.SaveChangesAsync(ct);
        await storage.DeleteAsync(document.StorageKey, CancellationToken.None);
    }

    public async Task<DocumentFile> OpenFileAsync(Guid id, CancellationToken ct)
    {
        var document = await RequireAsync(id, ct);
        var stream = await storage.OpenReadAsync(document.StorageKey, ct)
            ?? throw new NotFoundException("document.file_missing", "The file of this document is missing.");
        return new DocumentFile(stream, document.ContentType, document.FileName);
    }

    private bool SeesConfidential => Roles.CanEdit(currentUser.Role);

    private async Task<IReadOnlyList<DocumentDto>> ListAsync(IQueryable<Document> query, CancellationToken ct)
    {
        query = VisibleOnly(query);
        var list = await runner.ToListAsync(query.OrderByDescending(d => d.UploadedAt), ct);
        return await ToDtosAsync(list, ct);
    }

    private IQueryable<Document> VisibleOnly(IQueryable<Document> query)
    {
        if (SeesConfidential)
        {
            return query;
        }

        var confidentialTypeIds = types.Query().Where(t => t.IsConfidential).Select(t => t.Id);
        return query.Where(d => !confidentialTypeIds.Contains(d.DocumentTypeId));
    }

    /// <summary>Loads a document the current user may see; a hidden one is reported as not found.</summary>
    private async Task<Document> RequireAsync(Guid id, CancellationToken ct)
    {
        var document = await documents.GetAsync(id, ct);
        if (document is not null && !SeesConfidential
            && await runner.AnyAsync(types.Query().Where(t => t.Id == document.DocumentTypeId && t.IsConfidential), ct))
        {
            document = null;
        }

        return document ?? throw new NotFoundException("document.not_found", "Document not found.");
    }

    private async Task<DocumentDetails> BuildDetailsAsync(
        Guid lotId,
        Guid? typeId,
        string? newTypeName,
        DateOnly? documentDate,
        string? description,
        Guid? residentId,
        CancellationToken ct)
    {
        if (residentId is { } rid && !await runner.AnyAsync(residents.Query().Where(r => r.Id == rid), ct))
        {
            throw new NotFoundException("resident.not_found", "Resident not found.");
        }

        var type = await ResolveTypeAsync(typeId, newTypeName, ct);
        return new DocumentDetails(lotId, residentId, type, documentDate, description);
    }

    private async Task<Guid> ResolveTypeAsync(Guid? typeId, string? newTypeName, CancellationToken ct)
    {
        if ((typeId is null) == string.IsNullOrWhiteSpace(newTypeName))
        {
            throw new ValidationException("document_type.required", "Choose a document type or give a new type name.");
        }

        if (typeId is { } id)
        {
            var type = await types.GetAsync(id, ct)
                ?? throw new NotFoundException("document_type.not_found", "Document type not found.");
            return type.IsActive
                ? type.Id
                : throw new ValidationException("document_type.hidden", "This document type is hidden; choose another one.");
        }

        return (await DocumentTypeService.FindOrAddAsync(types, runner, newTypeName, ct)).Type.Id;
    }

    private async Task<Guid> RequireLotIdAsync(int number, CancellationToken ct) =>
        (await runner.ToListAsync(lots.Query().Where(l => l.Number == number).Select(l => l.Id), ct))
            .Cast<Guid?>()
            .FirstOrDefault()
        ?? throw new NotFoundException("lot.not_found", $"Lot {number} was not found.");

    private string RequireUserId() =>
        currentUser.Id ?? throw new InvalidOperationException("No logged-in user.");

    private static async Task<Stream> BufferAsync(Stream source, CancellationToken ct)
    {
        var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, ct);
        buffer.Position = 0;
        return buffer;
    }

    /// <summary>Converts documents to DTOs, looking up lot numbers and names in batches.</summary>
    private async Task<IReadOnlyList<DocumentDto>> ToDtosAsync(IReadOnlyCollection<Document> list, CancellationToken ct)
    {
        if (list.Count == 0)
        {
            return [];
        }

        var lotIds = list.Select(d => d.LotId).Distinct().ToList();
        var residentIds = list.Where(d => d.ResidentId != null).Select(d => d.ResidentId!.Value).Distinct().ToList();
        var typeIds = list.Select(d => d.DocumentTypeId).Distinct().ToList();
        var userIds = list.Select(d => d.UploadedByUserId).Distinct().ToList();

        var lotNumbers = (await runner.ToListAsync(
                lots.Query().Where(l => lotIds.Contains(l.Id)).Select(l => new { l.Id, l.Number }), ct))
            .ToDictionary(x => x.Id, x => x.Number);
        var residentNames = residentIds.Count == 0
            ? []
            : (await runner.ToListAsync(residents.Query().Where(r => residentIds.Contains(r.Id)), ct))
                .ToDictionary(r => r.Id, r => new ResidentSummary(r.Id, r.FirstName, r.LastName));
        var typeRefs = (await runner.ToListAsync(types.Query().Where(t => typeIds.Contains(t.Id)), ct))
            .ToDictionary(t => t.Id, t => new DocumentTypeRef(t.Id, t.Name, t.IsConfidential));
        var userNames = await identity.GetDisplayNamesAsync(userIds, ct);

        return list.Select(d => new DocumentDto(
            d.Id,
            lotNumbers.GetValueOrDefault(d.LotId),
            d.ResidentId is { } r ? residentNames.GetValueOrDefault(r) ?? new ResidentSummary(r, "?", "?") : null,
            typeRefs.GetValueOrDefault(d.DocumentTypeId) ?? new DocumentTypeRef(d.DocumentTypeId, "?", false),
            d.DocumentDate,
            d.Description,
            d.FileName,
            d.ContentType,
            d.SizeBytes,
            d.UploadedAt,
            new UserRef(d.UploadedByUserId, userNames.GetValueOrDefault(d.UploadedByUserId) ?? "?"))).ToList();
    }
}
