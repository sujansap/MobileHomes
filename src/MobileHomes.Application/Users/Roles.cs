namespace MobileHomes.Application.Users;

/// <summary>The fixed roles. Owner and Staff have the same rights; Helper reads only.</summary>
public static class Roles
{
    public const string Owner = "Owner";
    public const string Staff = "Staff";
    public const string Helper = "Helper";

    public static IReadOnlyList<string> All { get; } = [Owner, Staff, Helper];

    public static bool IsValid(string? role) => role is not null && All.Contains(role);

    /// <summary>Owner and Staff may change everything.</summary>
    public static bool CanEdit(string? role) => role is Owner or Staff;
}

/// <summary>Authorization policy names, used by the API endpoints.</summary>
public static class Policies
{
    /// <summary>Any role; for reading.</summary>
    public const string CanRead = nameof(CanRead);

    /// <summary>Owner and Staff; for every change and for managing accounts.</summary>
    public const string CanEdit = nameof(CanEdit);

    /// <summary>Any role; for writing notes, follow-ups and new note categories.</summary>
    public const string CanWriteNotes = nameof(CanWriteNotes);

    /// <summary>Logged in, even with a temporary password (auth endpoints only).</summary>
    public const string LoggedIn = nameof(LoggedIn);
}
