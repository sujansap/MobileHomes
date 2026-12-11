namespace MobileHomes.Application.Users;

/// <summary>A user account as Application sees it.</summary>
public sealed record UserInfo(
    string Id,
    string Email,
    string DisplayName,
    string Role,
    bool IsActive,
    bool MustChangePassword,
    bool IsLockedOut,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt);

/// <summary>
/// User accounts, implemented with ASP.NET Core Identity in Infrastructure.
/// Changes that affect access (password, role, active) also invalidate the user's
/// other sessions.
/// </summary>
public interface IIdentityService
{
    Task<IReadOnlyList<UserInfo>> ListAsync(CancellationToken ct);

    Task<UserInfo?> FindByIdAsync(string id, CancellationToken ct);

    Task<bool> EmailExistsAsync(string email, CancellationToken ct);

    Task<int> CountActiveOwnersAsync(CancellationToken ct);

    Task<UserInfo> CreateAsync(
        string email, string displayName, string role, string password, bool mustChangePassword, CancellationToken ct);

    Task UpdateAsync(string id, string displayName, string role, CancellationToken ct);

    /// <summary>Sets a new password, clears any lockout and sets the must-change flag.</summary>
    Task SetPasswordAsync(string id, string password, bool mustChange, CancellationToken ct);

    Task<bool> CheckPasswordAsync(string id, string password, CancellationToken ct);

    Task SetActiveAsync(string id, bool active, CancellationToken ct);

    /// <summary>Display names by user id; unknown ids are left out.</summary>
    Task<IReadOnlyDictionary<string, string>> GetDisplayNamesAsync(IEnumerable<string> ids, CancellationToken ct);
}

/// <summary>The logged-in user of the current request, if any.</summary>
public interface ICurrentUser
{
    string? Id { get; }

    /// <summary>One of <see cref="Roles"/>, or null when not logged in.</summary>
    string? Role { get; }
}
