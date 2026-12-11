using MobileHomes.Domain.Common;

namespace MobileHomes.Domain.Notes;

/// <summary>A user-defined category for notes ("Klacht", "Vraag factuur", ...).</summary>
public sealed class NoteCategory
{
    public const int MaxNameLength = 100;

    private NoteCategory() { }

    public NoteCategory(string name)
    {
        Id = Guid.CreateVersion7();
        IsActive = true;
        Rename(name);
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";

    /// <summary>Upper-cased name, for case-insensitive uniqueness.</summary>
    public string NormalizedName { get; private set; } = "";

    /// <summary>Hidden categories cannot be chosen for new notes but stay on old ones.</summary>
    public bool IsActive { get; private set; }

    public static string Normalize(string name) => name.Trim().ToUpperInvariant();

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("category.name_required", "A category needs a name.");
        }

        name = name.Trim();
        if (name.Length > MaxNameLength)
        {
            throw new DomainException("category.name_too_long", $"A category name can be at most {MaxNameLength} characters.");
        }

        Name = name;
        NormalizedName = Normalize(name);
    }

    public void Hide() => IsActive = false;

    public void Show() => IsActive = true;
}
