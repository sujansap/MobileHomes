using MobileHomes.Application.Common;
using MobileHomes.Application.Users;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class UserServiceTests
{
    private const string GoodPassword = "een lange zin als wachtwoord";
    private static readonly CancellationToken Ct = CancellationToken.None;

    private readonly FakeIdentityService _identity = new();
    private readonly FakeCurrentUser _current = new();
    private readonly FakeIdentityService.User _me;
    private UserService Service => new(_identity, _current);

    public UserServiceTests()
    {
        _me = _identity.Add(Roles.Staff, "ik@park.nl");
        _current.Id = _me.Id;
    }

    private async Task<string> CodeOfAsync(Func<Task> act) =>
        (await Assert.ThrowsAnyAsync<AppException>(act)).Code;

    [Fact]
    public async Task Created_user_must_change_password()
    {
        var user = await Service.CreateAsync(new CreateUserInput(" helper@park.nl ", " Piet ", Roles.Helper, GoodPassword), Ct);

        Assert.Equal("helper@park.nl", user.Email);
        Assert.Equal("Piet", user.DisplayName);
        Assert.Equal(Roles.Helper, user.Role);
        Assert.True(user.MustChangePassword);
    }

    [Theory]
    [InlineData("geen-email", "Piet", Roles.Helper, GoodPassword, "user.email_invalid")]
    [InlineData("p@park.nl", " ", Roles.Helper, GoodPassword, "user.name_required")]
    [InlineData("p@park.nl", "Piet", "Admin", GoodPassword, "user.role_invalid")]
    [InlineData("p@park.nl", "Piet", Roles.Helper, "kort12345", "user.password_too_short")]
    public async Task Create_validates_input(string email, string name, string role, string password, string code)
    {
        Assert.Equal(code, await CodeOfAsync(() => Service.CreateAsync(new(email, name, role, password), Ct)));
        Assert.Single(_identity.Users);
    }

    [Fact]
    public async Task Password_of_exactly_twelve_characters_is_allowed()
    {
        var user = await Service.CreateAsync(new("p@park.nl", "Piet", Roles.Helper, "123456789012"), Ct);

        Assert.NotNull(user);
    }

    [Fact]
    public async Task Duplicate_email_is_a_conflict()
    {
        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => Service.CreateAsync(new("IK@park.nl", "Ik", Roles.Staff, GoodPassword), Ct));

        Assert.Equal("user.email_taken", ex.Code);
    }

    [Fact]
    public async Task Cannot_change_own_role()
    {
        Assert.Equal(
            "user.cannot_change_self",
            await CodeOfAsync(() => Service.UpdateAsync(_me.Id, new("Ik", Roles.Helper), Ct)));
    }

    [Fact]
    public async Task Can_change_own_name()
    {
        var updated = await Service.UpdateAsync(_me.Id, new("Nieuwe naam", Roles.Staff), Ct);

        Assert.Equal("Nieuwe naam", updated.DisplayName);
    }

    [Fact]
    public async Task Cannot_change_role_of_last_active_owner()
    {
        var owner = _identity.Add(Roles.Owner, "baas@park.nl");
        _identity.Add(Roles.Owner, "oud@park.nl", active: false);

        Assert.Equal(
            "user.last_owner",
            await CodeOfAsync(() => Service.UpdateAsync(owner.Id, new("Baas", Roles.Staff), Ct)));
    }

    [Fact]
    public async Task Staff_can_change_an_owner_when_another_owner_remains()
    {
        var owner = _identity.Add(Roles.Owner, "baas@park.nl");
        _identity.Add(Roles.Owner, "baas2@park.nl");

        var updated = await Service.UpdateAsync(owner.Id, new("Baas", Roles.Staff), Ct);

        Assert.Equal(Roles.Staff, updated.Role);
    }

    [Fact]
    public async Task Cannot_deactivate_yourself()
    {
        Assert.Equal("user.cannot_change_self", await CodeOfAsync(() => Service.DeactivateAsync(_me.Id, Ct)));
        Assert.True(_me.IsActive);
    }

    [Fact]
    public async Task Cannot_deactivate_last_active_owner()
    {
        var owner = _identity.Add(Roles.Owner, "baas@park.nl");

        Assert.Equal("user.last_owner", await CodeOfAsync(() => Service.DeactivateAsync(owner.Id, Ct)));
        Assert.True(owner.IsActive);
    }

    [Fact]
    public async Task Deactivate_and_reactivate()
    {
        var helper = _identity.Add(Roles.Helper, "helper@park.nl");

        Assert.False((await Service.DeactivateAsync(helper.Id, Ct)).IsActive);
        Assert.True((await Service.ActivateAsync(helper.Id, Ct)).IsActive);
    }

    [Fact]
    public async Task Reset_password_sets_must_change_and_unlocks()
    {
        var helper = _identity.Add(Roles.Helper, "helper@park.nl");
        helper.IsLockedOut = true;

        var user = await Service.ResetPasswordAsync(helper.Id, new(GoodPassword), Ct);

        Assert.True(user.MustChangePassword);
        Assert.False(user.IsLockedOut);
        Assert.Equal(GoodPassword, helper.Password);
    }

    [Fact]
    public async Task Unknown_user_is_not_found()
    {
        Assert.Equal("user.not_found", await CodeOfAsync(() => Service.ActivateAsync("nope", Ct)));
    }

    [Fact]
    public async Task Change_own_password_clears_must_change()
    {
        _me.MustChangePassword = true;

        await Service.ChangeOwnPasswordAsync(new("correct horse battery", GoodPassword), Ct);

        Assert.False(_me.MustChangePassword);
        Assert.Equal(GoodPassword, _me.Password);
    }

    [Fact]
    public async Task Change_own_password_with_wrong_current_password_is_rejected()
    {
        Assert.Equal(
            "auth.wrong_password",
            await CodeOfAsync(() => Service.ChangeOwnPasswordAsync(new("fout", GoodPassword), Ct)));
    }

    [Fact]
    public async Task New_password_must_differ_and_be_long_enough()
    {
        Assert.Equal(
            "user.password_unchanged",
            await CodeOfAsync(() => Service.ChangeOwnPasswordAsync(new("correct horse battery", "correct horse battery"), Ct)));
        Assert.Equal(
            "user.password_too_short",
            await CodeOfAsync(() => Service.ChangeOwnPasswordAsync(new("correct horse battery", "kort"), Ct)));
    }

    [Fact]
    public async Task First_owner_is_created_when_no_active_owner_exists()
    {
        _identity.Add(Roles.Owner, "oud@park.nl", active: false);

        var owner = await Service.CreateFirstOwnerAsync("baas@park.nl", "Baas", GoodPassword, Ct);

        Assert.Equal(Roles.Owner, owner.Role);
        Assert.False(owner.MustChangePassword);
    }

    [Fact]
    public async Task First_owner_is_refused_when_an_active_owner_exists()
    {
        _identity.Add(Roles.Owner, "baas@park.nl");

        Assert.Equal(
            "user.owner_exists",
            await CodeOfAsync(() => Service.CreateFirstOwnerAsync("nog@park.nl", "Nog een", GoodPassword, Ct)));
    }

    [Fact]
    public async Task List_puts_active_users_first_then_by_name()
    {
        _identity.Add(Roles.Helper, "anna@park.nl", active: false);
        _identity.Add(Roles.Helper, "bob@park.nl");

        var list = await Service.ListAsync(Ct);

        Assert.Equal(["bob", "ik", "anna"], list.Select(u => u.DisplayName));
    }
}
