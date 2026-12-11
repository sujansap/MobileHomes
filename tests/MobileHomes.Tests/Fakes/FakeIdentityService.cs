using MobileHomes.Application.Common;
using MobileHomes.Application.Users;

namespace MobileHomes.Tests.Fakes;

internal sealed class FakeIdentityService : IIdentityService
{
    public sealed class User
    {
        public required string Id { get; init; }
        public required string Email { get; init; }
        public required string DisplayName { get; set; }
        public required string Role { get; set; }
        public required string Password { get; set; }
        public bool IsActive { get; set; } = true;
        public bool MustChangePassword { get; set; }
        public bool IsLockedOut { get; set; }
    }

    public List<User> Users { get; } = [];

    public User Add(string role, string email, bool active = true, string password = "correct horse battery")
    {
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            DisplayName = email.Split('@')[0],
            Role = role,
            Password = password,
            IsActive = active,
        };
        Users.Add(user);
        return user;
    }

    public Task<IReadOnlyList<UserInfo>> ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<UserInfo>>(Users.Select(Map).ToList());

    public Task<UserInfo?> FindByIdAsync(string id, CancellationToken ct) =>
        Task.FromResult(Users.Where(u => u.Id == id).Select(Map).FirstOrDefault());

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        Task.FromResult(Users.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));

    public Task<int> CountActiveOwnersAsync(CancellationToken ct) =>
        Task.FromResult(Users.Count(u => u is { Role: Roles.Owner, IsActive: true }));

    public Task<UserInfo> CreateAsync(
        string email, string displayName, string role, string password, bool mustChangePassword, CancellationToken ct)
    {
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            DisplayName = displayName,
            Role = role,
            Password = password,
            MustChangePassword = mustChangePassword,
        };
        Users.Add(user);
        return Task.FromResult(Map(user));
    }

    public Task UpdateAsync(string id, string displayName, string role, CancellationToken ct)
    {
        var user = Require(id);
        user.DisplayName = displayName;
        user.Role = role;
        return Task.CompletedTask;
    }

    public Task SetPasswordAsync(string id, string password, bool mustChange, CancellationToken ct)
    {
        var user = Require(id);
        user.Password = password;
        user.MustChangePassword = mustChange;
        user.IsLockedOut = false;
        return Task.CompletedTask;
    }

    public Task<bool> CheckPasswordAsync(string id, string password, CancellationToken ct) =>
        Task.FromResult(Require(id).Password == password);

    public Task SetActiveAsync(string id, bool active, CancellationToken ct)
    {
        Require(id).IsActive = active;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, string>> GetDisplayNamesAsync(IEnumerable<string> ids, CancellationToken ct)
    {
        var wanted = ids.ToHashSet();
        return Task.FromResult<IReadOnlyDictionary<string, string>>(
            Users.Where(u => wanted.Contains(u.Id)).ToDictionary(u => u.Id, u => u.DisplayName));
    }

    private User Require(string id) =>
        Users.SingleOrDefault(u => u.Id == id) ?? throw new NotFoundException("user.not_found", "not found");

    private static UserInfo Map(User u) => new(
        u.Id, u.Email, u.DisplayName, u.Role, u.IsActive, u.MustChangePassword, u.IsLockedOut, DateTimeOffset.UnixEpoch, null);
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public string? Id { get; set; }

    public string? Role { get; set; }
}
