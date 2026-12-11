using System.Net.Mail;
using MobileHomes.Application.Common;

namespace MobileHomes.Application.Users;

/// <summary>Account management and the rules around it.</summary>
public sealed class UserService(IIdentityService identity, ICurrentUser currentUser)
{
    public const int MinPasswordLength = 12;
    public const int MaxNameLength = 200;

    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct) =>
        (await identity.ListAsync(ct))
            .OrderBy(u => !u.IsActive)
            .ThenBy(u => u.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Select(UserDto.From)
            .ToList();

    public async Task<CurrentUserDto> GetCurrentAsync(CancellationToken ct) =>
        CurrentUserDto.From(await RequireAsync(RequireCurrentId(), ct));

    public async Task<UserDto> CreateAsync(CreateUserInput input, CancellationToken ct)
    {
        var email = ValidEmail(input.Email);
        var name = ValidName(input.DisplayName);
        ValidRole(input.Role);
        ValidPassword(input.TemporaryPassword);

        if (await identity.EmailExistsAsync(email, ct))
        {
            throw new ConflictException("user.email_taken", "A user with this email already exists.");
        }

        var created = await identity.CreateAsync(
            email, name, input.Role, input.TemporaryPassword, mustChangePassword: true, ct);
        return UserDto.From(created);
    }

    public async Task<UserDto> UpdateAsync(string id, UpdateUserInput input, CancellationToken ct)
    {
        var user = await RequireAsync(id, ct);
        var name = ValidName(input.DisplayName);
        ValidRole(input.Role);

        if (input.Role != user.Role)
        {
            EnsureNotSelf(id);
            await EnsureNotLastActiveOwnerAsync(user, ct);
        }

        await identity.UpdateAsync(id, name, input.Role, ct);
        return UserDto.From(await RequireAsync(id, ct));
    }

    public async Task<UserDto> ResetPasswordAsync(string id, ResetPasswordInput input, CancellationToken ct)
    {
        await RequireAsync(id, ct);
        ValidPassword(input.TemporaryPassword);
        await identity.SetPasswordAsync(id, input.TemporaryPassword, mustChange: true, ct);
        return UserDto.From(await RequireAsync(id, ct));
    }

    public async Task<UserDto> DeactivateAsync(string id, CancellationToken ct)
    {
        var user = await RequireAsync(id, ct);
        EnsureNotSelf(id);
        await EnsureNotLastActiveOwnerAsync(user, ct);
        await identity.SetActiveAsync(id, false, ct);
        return UserDto.From(await RequireAsync(id, ct));
    }

    public async Task<UserDto> ActivateAsync(string id, CancellationToken ct)
    {
        await RequireAsync(id, ct);
        await identity.SetActiveAsync(id, true, ct);
        return UserDto.From(await RequireAsync(id, ct));
    }

    /// <summary>The logged-in user changes their own password; clears the must-change flag.</summary>
    public async Task ChangeOwnPasswordAsync(ChangePasswordInput input, CancellationToken ct)
    {
        var id = RequireCurrentId();
        if (!await identity.CheckPasswordAsync(id, input.CurrentPassword, ct))
        {
            throw new ValidationException("auth.wrong_password", "The current password is wrong.");
        }

        ValidPassword(input.NewPassword);
        if (input.NewPassword == input.CurrentPassword)
        {
            throw new ValidationException("user.password_unchanged", "The new password must differ from the current one.");
        }

        await identity.SetPasswordAsync(id, input.NewPassword, mustChange: false, ct);
    }

    /// <summary>
    /// Creates an Owner from the command line. Only allowed when no active Owner exists,
    /// so it also recovers access if every Owner was deactivated.
    /// </summary>
    public async Task<UserDto> CreateFirstOwnerAsync(string email, string displayName, string password, CancellationToken ct)
    {
        if (await identity.CountActiveOwnersAsync(ct) > 0)
        {
            throw new ConflictException("user.owner_exists", "An active Owner already exists; use the Gebruikers page.");
        }

        var validEmail = ValidEmail(email);
        var name = ValidName(displayName);
        ValidPassword(password);
        if (await identity.EmailExistsAsync(validEmail, ct))
        {
            throw new ConflictException("user.email_taken", "A user with this email already exists.");
        }

        var created = await identity.CreateAsync(validEmail, name, Roles.Owner, password, mustChangePassword: false, ct);
        return UserDto.From(created);
    }

    private async Task<UserInfo> RequireAsync(string id, CancellationToken ct) =>
        await identity.FindByIdAsync(id, ct) ?? throw new NotFoundException("user.not_found", "User not found.");

    private string RequireCurrentId() =>
        currentUser.Id ?? throw new InvalidOperationException("No logged-in user.");

    private void EnsureNotSelf(string id)
    {
        if (id == currentUser.Id)
        {
            throw new ValidationException("user.cannot_change_self", "You cannot change your own role or deactivate yourself.");
        }
    }

    private async Task EnsureNotLastActiveOwnerAsync(UserInfo user, CancellationToken ct)
    {
        if (user is { Role: Roles.Owner, IsActive: true } && await identity.CountActiveOwnersAsync(ct) <= 1)
        {
            throw new ValidationException("user.last_owner", "There must always be at least one active Owner.");
        }
    }

    private static string ValidEmail(string? email)
    {
        email = email?.Trim();
        if (string.IsNullOrEmpty(email) || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
        {
            throw new ValidationException("user.email_invalid", "The email address is not valid.");
        }

        return email;
    }

    private static string ValidName(string? name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
        {
            throw new ValidationException("user.name_required", "A name of at most 200 characters is required.");
        }

        return name;
    }

    private static void ValidRole(string? role)
    {
        if (!Roles.IsValid(role))
        {
            throw new ValidationException("user.role_invalid", "Unknown role.");
        }
    }

    private static void ValidPassword(string? password)
    {
        if (password is null || password.Length < MinPasswordLength)
        {
            throw new ValidationException(
                "user.password_too_short", $"A password needs at least {MinPasswordLength} characters.");
        }
    }
}
