using MobileHomes.Domain.Common;

namespace MobileHomes.Domain.Documents;

/// <summary>What a user can change about a document: everything except the file itself.</summary>
public sealed record DocumentDetails(
    Guid LotId,
    Guid? ResidentId,
    Guid DocumentTypeId,
    DateOnly? DocumentDate,
    string? Description);

/// <summary>The stored file behind a document. The bytes live in file storage under <see cref="StorageKey"/>.</summary>
public sealed record StoredFile(string FileName, string ContentType, long SizeBytes, string StorageKey);

/// <summary>
/// A scanned document or photo filed on a lot. The record holds the metadata; the file
/// itself is kept outside the database.
/// </summary>
public sealed class Document
{
    public const int MaxFileNameLength = 255;
    public const int MaxDescriptionLength = 1000;
    public const int MaxContentTypeLength = 100;
    public const int MaxStorageKeyLength = 100;

    private Document() { }

    public static Document Create(DocumentDetails details, StoredFile file, string uploadedByUserId, DateTimeOffset now)
    {
        if (file.SizeBytes <= 0)
        {
            throw new DomainException("document.file_required", "A document needs a non-empty file.");
        }

        if (string.IsNullOrWhiteSpace(file.StorageKey) || file.StorageKey.Length > MaxStorageKeyLength)
        {
            throw new ArgumentException("Invalid storage key.", nameof(file));
        }

        var document = new Document
        {
            Id = Guid.CreateVersion7(),
            FileName = CleanFileName(file.FileName),
            ContentType = file.ContentType,
            SizeBytes = file.SizeBytes,
            StorageKey = file.StorageKey,
            UploadedAt = now.ToUniversalTime(),
            UploadedByUserId = uploadedByUserId,
        };
        document.Update(details);
        return document;
    }

    public Guid Id { get; private set; }
    public Guid LotId { get; private set; }
    public Guid? ResidentId { get; private set; }
    public Guid DocumentTypeId { get; private set; }

    /// <summary>Original file name (without any folder part), used for downloads.</summary>
    public string FileName { get; private set; } = "";

    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }

    /// <summary>Key in file storage; generated, never derived from the file name.</summary>
    public string StorageKey { get; private set; } = "";

    /// <summary>Date on the document itself (e.g. when a contract was signed).</summary>
    public DateOnly? DocumentDate { get; private set; }

    public string? Description { get; private set; }
    public DateTimeOffset UploadedAt { get; private set; }
    public string UploadedByUserId { get; private set; } = "";

    public void Update(DocumentDetails details)
    {
        var description = string.IsNullOrWhiteSpace(details.Description) ? null : details.Description.Trim();
        if (description is { Length: > MaxDescriptionLength })
        {
            throw new DomainException(
                "document.description_too_long", $"A description can be at most {MaxDescriptionLength} characters.");
        }

        LotId = details.LotId;
        ResidentId = details.ResidentId;
        DocumentTypeId = details.DocumentTypeId;
        DocumentDate = details.DocumentDate;
        Description = description;
    }

    /// <summary>
    /// Strips folder parts (browsers on some systems send a full path) and control
    /// characters, and shortens the name while keeping its extension.
    /// </summary>
    public static string CleanFileName(string? fileName)
    {
        var name = (fileName ?? "").Replace('\\', '/');
        name = name[(name.LastIndexOf('/') + 1)..];
        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();

        if (name.Length == 0 || name is "." or "..")
        {
            throw new DomainException("document.file_name_required", "The file needs a name.");
        }

        if (name.Length > MaxFileNameLength)
        {
            var extension = Path.GetExtension(name);
            if (extension.Length > 20)
            {
                extension = "";
            }

            name = name[..(MaxFileNameLength - extension.Length)] + extension;
        }

        return name;
    }
}
