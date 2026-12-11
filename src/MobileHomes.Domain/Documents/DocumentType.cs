using MobileHomes.Domain.Common;

namespace MobileHomes.Domain.Documents;

/// <summary>A user-defined document type ("Contract", "ID-kopie", ...).</summary>
public sealed class DocumentType
{
    public const int MaxNameLength = 100;

    private DocumentType() { }

    public DocumentType(string name)
    {
        Id = Guid.CreateVersion7();
        IsActive = true;
        Rename(name);
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";

    /// <summary>Upper-cased name, for case-insensitive uniqueness.</summary>
    public string NormalizedName { get; private set; } = "";

    /// <summary>Hidden types cannot be chosen for new documents but stay on old ones.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Documents of a confidential type are only visible to Owner and Staff.</summary>
    public bool IsConfidential { get; private set; }

    public static string Normalize(string name) => name.Trim().ToUpperInvariant();

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("document_type.name_required", "A document type needs a name.");
        }

        name = name.Trim();
        if (name.Length > MaxNameLength)
        {
            throw new DomainException(
                "document_type.name_too_long", $"A document type name can be at most {MaxNameLength} characters.");
        }

        Name = name;
        NormalizedName = Normalize(name);
    }

    public void Hide() => IsActive = false;

    public void Show() => IsActive = true;

    public void SetConfidential(bool confidential) => IsConfidential = confidential;
}
