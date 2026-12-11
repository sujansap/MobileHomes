using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MobileHomes.Application.Common;
using MobileHomes.Application.Users;

namespace MobileHomes.Infrastructure.Identity;

internal sealed class IdentityService(UserManager<AppUser> users, TimeProvider clock) : IIdentityService
{
    public async Task<IReadOnlyList<UserInfo>> ListAsync(CancellationToken ct)
    {
        var all = await users.Users.ToListAsync(ct);
        var result = new List<UserInfo>(all.Count);
        foreach (var user in all)
        {
            result.Add(await MapAsync(user));
        }

        return result;
    }

    public async Task<UserInfo?> FindByIdAsync(string id, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(id);
        return user is null ? null : await MapAsync(user);
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        await users.FindByEmailAsync(email) is not null;

    public async Task<int> CountActiveOwnersAsync(CancellationToken ct) =>
        (await users.GetUsersInRoleAsync(Roles.Owner)).Count(u => u.IsActive);

    public async Task<UserInfo> CreateAsync(
        string email, string displayName, string role, string password, bool mustChangePassword, CancellationToken ct)
    {
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            IsActive = true,
            MustChangePassword = mustChangePassword,
            CreatedAt = clock.GetUtcNow(),
            LockoutEnabled = true,
        };

        Check(await users.CreateAsync(user, password));
        Check(await users.AddToRoleAsync(user, role));
        return await MapAsync(user);
    }

    public async Task UpdateAsync(string id, string displayName, string role, CancellationToken ct)
    {
        var user = await RequireAsync(id);
        user.DisplayName = displayName;
        Check(await users.UpdateAsync(user));

        var currentRoles = await users.GetRolesAsync(user);
        if (!currentRoles.SequenceEqual([role]))
        {
            Check(await users.RemoveFromRolesAsync(user, currentRoles));
            Check(await users.AddToRoleAsync(user, role));
            // Existing sessions still carry the old role; make them log in again.
            Check(await users.UpdateSecurityStampAsync(user));
        }
    }

    public async Task SetPasswordAsync(string id, string password, bool mustChange, CancellationToken ct)
    {
        var user = await RequireAsync(id);

        // Validate first, so a rejected password never leaves the account without one.
        foreach (var validator in users.PasswordValidators)
        {
            Check(await validator.ValidateAsync(users, user, password));
        }

        if (await users.HasPasswordAsync(user))
        {
            Check(await users.RemovePasswordAsync(user));
        }

        Check(await users.AddPasswordAsync(user, password)); // also renews the security stamp
        user.MustChangePassword = mustChange;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        Check(await users.UpdateAsync(user));
    }

    public async Task<bool> CheckPasswordAsync(string id, string password, CancellationToken ct) =>
        await users.CheckPasswordAsync(await RequireAsync(id), password);

    public async Task SetActiveAsync(string id, bool active, CancellationToken ct)
    {
        var user = await RequireAsync(id);
        user.IsActive = active;
        Check(await users.UpdateAsync(user));
        Check(await users.UpdateSecurityStampAsync(user)); // ends existing sessions
    }

    public async Task<IReadOnlyDictionary<string, string>> GetDisplayNamesAsync(IEnumerable<string> ids, CancellationToken ct)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return new Dictionary<string, string>();
        }

        return await users.Users
            .Where(u => idList.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName, ct);
    }

    private async Task<AppUser> RequireAsync(string id) =>
        await users.FindByIdAsync(id) ?? throw new NotFoundException("user.not_found", "User not found.");

    private async Task<UserInfo> MapAsync(AppUser u) => new(
        u.Id,
        u.Email ?? "",
        u.DisplayName,
        (await users.GetRolesAsync(u)).FirstOrDefault() ?? "",
        u.IsActive,
        u.MustChangePassword,
        u.LockoutEnd is { } end && end > clock.GetUtcNow(),
        u.CreatedAt,
        u.LastLoginAt);

    private static void Check(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var codes = result.Errors.Select(e => e.Code).ToList();
        if (codes.Any(c => c is "DuplicateEmail" or "DuplicateUserName"))
        {
            throw new ConflictException("user.email_taken", "A user with this email already exists.");
        }

        if (codes.Any(c => c.StartsWith("Password", StringComparison.Ordinal)))
        {
            throw new ValidationException("user.password_too_short", string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        throw new InvalidOperationException("Identity error: " + string.Join("; ", codes));
    }
}
