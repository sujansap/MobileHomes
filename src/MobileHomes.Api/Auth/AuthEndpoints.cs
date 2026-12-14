using Microsoft.AspNetCore.Identity;
using MobileHomes.Api.Demo;
using MobileHomes.Application.Demo;
using MobileHomes.Application.Users;
using MobileHomes.Infrastructure.Identity;

namespace MobileHomes.Api.Auth;

public sealed record LoginInput(string Email, string Password, bool RememberMe);

public sealed record DemoLoginInput(string? Role);

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        auth.MapPost("/login", LoginAsync).AllowAnonymous();

        // Logs in without a password, so outside the demo this endpoint must not exist at all.
        if (app.ServiceProvider.GetRequiredService<DemoSettings>().Enabled)
        {
            auth.MapPost("/demo-login", DemoLoginAsync).AllowAnonymous();
        }

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization(Policies.LoggedIn);

        auth.MapGet("/me", (UserService users, CancellationToken ct) => users.GetCurrentAsync(ct))
            .RequireAuthorization(Policies.LoggedIn);

        auth.MapPost("/change-password", async (
            ChangePasswordInput input,
            UserService users,
            SignInManager<AppUser> signIn,
            HttpContext http,
            CancellationToken ct) =>
        {
            await users.ChangeOwnPasswordAsync(input, ct);
            // New cookie: new security stamp, and no must-change-password claim any more.
            var user = await signIn.UserManager.GetUserAsync(http.User);
            await signIn.RefreshSignInAsync(user!);
            return await users.GetCurrentAsync(ct);
        }).RequireAuthorization(Policies.LoggedIn).WithMetadata(new DisabledInDemo());

        return app;
    }

    private static async Task<IResult> LoginAsync(
        LoginInput input, SignInManager<AppUser> signIn, TimeProvider clock, DemoSettings demo, CancellationToken ct)
    {
        var user = await signIn.UserManager.FindByEmailAsync(input.Email?.Trim() ?? "");
        if (user is null || !user.IsActive || string.IsNullOrEmpty(input.Password))
        {
            return Failed("auth.invalid_credentials", "Wrong email or password.");
        }

        var result = await signIn.PasswordSignInAsync(user, input.Password, input.RememberMe, lockoutOnFailure: !demo.Enabled);
        if (result.IsLockedOut)
        {
            return Failed("auth.locked_out", "Too many attempts; the account is locked for a while.");
        }

        if (!result.Succeeded)
        {
            return Failed("auth.invalid_credentials", "Wrong email or password.");
        }

        return await LoggedInAsync(user, signIn, clock);
    }

    /// <summary>Online demo only: logs in one of the two demo accounts, chosen by role.</summary>
    private static async Task<IResult> DemoLoginAsync(DemoLoginInput input, SignInManager<AppUser> signIn, TimeProvider clock)
    {
        var email = input.Role switch
        {
            Roles.Owner => DemoSeeder.OwnerEmail,
            Roles.Helper => DemoSeeder.HelperEmail,
            _ => null,
        };
        if (email is null || await signIn.UserManager.FindByEmailAsync(email) is not { IsActive: true } user)
        {
            return Failed("auth.invalid_credentials", "Unknown demo account.");
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return await LoggedInAsync(user, signIn, clock);
    }

    private static async Task<IResult> LoggedInAsync(AppUser user, SignInManager<AppUser> signIn, TimeProvider clock)
    {
        user.LastLoginAt = clock.GetUtcNow();
        await signIn.UserManager.UpdateAsync(user);
        var role = (await signIn.UserManager.GetRolesAsync(user)).FirstOrDefault() ?? "";
        return Results.Ok(new CurrentUserDto(user.Id, user.Email ?? "", user.DisplayName, role, user.MustChangePassword));
    }

    private static IResult Failed(string code, string title) => Results.Problem(
        title: title,
        statusCode: StatusCodes.Status401Unauthorized,
        extensions: new Dictionary<string, object?> { ["code"] = code });
}
