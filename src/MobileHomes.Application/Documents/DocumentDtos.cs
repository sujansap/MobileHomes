using MobileHomes.Application.Notes;
using MobileHomes.Application.Residents;

namespace MobileHomes.Application.Documents;

/// <summary>Upload limits; from configuration (<c>Documents:MaxFileSizeMb</c>).</summary>
public sealed record DocumentSettings(long MaxFileSizeBytes)
{
    public const int DefaultMaxFileSizeMb = 20;

    public static DocumentSettings FromMegabytes(int megabytes) => new(megabytes * 1024L * 1024L);
}

public sealed record DocumentTypeRef(Guid Id, string Name, bool IsConfidential);

public sealed record DocumentDto(
    Guid Id,
    int LotNumber,
    ResidentSummary? Resident,
    DocumentTypeRef Type,
    DateOnly? DocumentDate,
    string? Description,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset UploadedAt,
    UserRef UploadedBy);

/// <summary>
/// One uploaded file plus its details. Give either <see cref="TypeId"/> or
/// <see cref="NewTypeName"/>. <see cref="SizeBytes"/> is the real size of <see cref="Content"/>.
/// </summary>
public sealed record UploadDocumentInput(
    string? FileName,
    long SizeBytes,
    Stream Content,
    Guid? TypeId = null,
    string? NewTypeName = null,
    DateOnly? DocumentDate = null,
    string? Description = null,
    Guid? ResidentId = null);

/// <summary>Give either <see cref="TypeId"/> or <see cref="NewTypeName"/>.</summary>
public sealed record UpdateDocumentInput(
    int LotNumber,
    Guid? TypeId = null,
    string? NewTypeName = null,
    DateOnly? DocumentDate = null,
    string? Description = null,
    Guid? ResidentId = null);

/// <summary>An opened file for viewing or downloading. The caller disposes <see cref="Content"/>.</summary>
public sealed record DocumentFile(Stream Content, string ContentType, string FileName);

public sealed record DocumentTypeDto(Guid Id, string Name, bool IsActive, bool IsConfidential);

public sealed record CreateDocumentTypeInput(string Name, bool IsConfidential = false);

public sealed record UpdateDocumentTypeInput(string Name, bool IsActive, bool IsConfidential);
