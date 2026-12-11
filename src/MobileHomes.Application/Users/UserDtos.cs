namespace MobileHomes.Application.Users;

public sealed record UserDto(
    string Id,
    string Email,
    string DisplayName,
    string Role,
    bool IsActive,
    bool IsLockedOut,
    bool MustChangePassword,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt)
{
    public static UserDto From(UserInfo u) => new(
        u.Id, u.Email, u.DisplayName, u.Role, u.IsActive, u.IsLockedOut, u.MustChangePassword, u.CreatedAt, u.LastLoginAt);
}

public sealed record CurrentUserDto(string Id, string Email, string DisplayName, string Role, bool MustChangePassword)
{
    public static CurrentUserDto From(UserInfo u) => new(u.Id, u.Email, u.DisplayName, u.Role, u.MustChangePassword);
}

public sealed record CreateUserInput(string Email, string DisplayName, string Role, string TemporaryPassword);

public sealed record UpdateUserInput(string DisplayName, string Role);

public sealed record ResetPasswordInput(string TemporaryPassword);

public sealed record ChangePasswordInput(string CurrentPassword, string NewPassword);
