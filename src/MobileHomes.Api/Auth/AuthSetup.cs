using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MobileHomes.Application.Users;
using MobileHomes.Infrastructure;
using MobileHomes.Infrastructure.Identity;

namespace MobileHomes.Api.Auth;

public static class AuthSetup
{
    public static IServiceCollection AddMobileHomesAuth(this IServiceCollection services, IHostEnvironment environment)
    {
        services.AddInfrastructureIdentity().AddSignInManager();

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "MobileHomes.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;
            // An API answers with status codes, never with a redirect to a login page.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        // Deactivation, role and password changes renew the security stamp; existing
        // cookies are checked against it every minute.
        services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

        var passwordChanged = new PasswordChangedRequirement();
        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.LoggedIn, p => p.RequireAuthenticatedUser())
            .AddPolicy(Policies.CanRead, p => p
                .RequireRole(Roles.Owner, Roles.Staff, Roles.Helper)
                .AddRequirements(passwordChanged))
            .AddPolicy(Policies.CanWriteNotes, p => p
                .RequireRole(Roles.Owner, Roles.Staff, Roles.Helper)
                .AddRequirements(passwordChanged))
            .AddPolicy(Policies.CanEdit, p => p
                .RequireRole(Roles.Owner, Roles.Staff)
                .AddRequirements(passwordChanged))
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(passwordChanged)
                .Build());

        services.AddSingleton<IAuthorizationHandler, PasswordChangedHandler>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationResultHandler>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        return services;
    }
}

/// <summary>Fails while the user still has a temporary password.</summary>
public sealed class PasswordChangedRequirement : IAuthorizationRequirement;

internal sealed class PasswordChangedHandler : AuthorizationHandler<PasswordChangedRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PasswordChangedRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated == true && !context.User.HasClaim(c => c.Type == AppClaimTypes.MustChangePassword))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Writes 401/403 as ProblemDetails with a code the frontend translates.</summary>
internal sealed class ApiAuthorizationResultHandler(IProblemDetailsService problemDetails) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, "auth.required", "Login required.");
        }
        else if (authorizeResult.Forbidden)
        {
            var mustChange = authorizeResult.AuthorizationFailure?.FailedRequirements.OfType<PasswordChangedRequirement>().Any() == true
                && context.User.Identity?.IsAuthenticated == true;
            await WriteAsync(
                context,
                StatusCodes.Status403Forbidden,
                mustChange ? "auth.password_change_required" : "auth.forbidden",
                mustChange ? "Change your temporary password first." : "Not allowed for your role.");
        }
        else
        {
            await _default.HandleAsync(next, context, policy, authorizeResult);
        }
    }

    private async Task WriteAsync(HttpContext context, int status, string code, string title)
    {
        context.Response.StatusCode = status;
        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Extensions = { ["code"] = code } },
        });
    }
}

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? Id => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? Role => accessor.HttpContext?.User.FindFirstValue(ClaimTypes.Role);
}
