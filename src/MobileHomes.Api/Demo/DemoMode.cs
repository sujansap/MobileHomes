using System.Threading.RateLimiting;
using MobileHomes.Application.Common;
using MobileHomes.Application.Demo;
using MobileHomes.Application.Users;
using MobileHomes.Infrastructure.Demo;

namespace MobileHomes.Api.Demo;

/// <summary>Configuration of the online demo (<c>Demo:Enabled</c>, <c>Demo:Password</c>); off by default.</summary>
public sealed record DemoSettings(bool Enabled, string Password)
{
    public const int MaxFileSizeMb = 2;

    /// <summary>Always the demo's own folder: a reset empties it, so configuration is ignored on purpose.</summary>
    public static string FilesPath => Path.Combine(Path.GetTempPath(), DemoReset.FilesFolderName);

    public static DemoSettings From(IConfiguration configuration)
    {
        var settings = new DemoSettings(configuration.GetValue("Demo:Enabled", false), configuration["Demo:Password"] ?? "");
        return settings.Enabled && settings.Password.Length < UserService.MinPasswordLength
            ? throw new InvalidOperationException($"Demo:Password must have at least {UserService.MinPasswordLength} characters.")
            : settings;
    }
}

/// <summary>Marks an endpoint that is switched off in the demo, because visitors share the accounts.</summary>
public sealed class DisabledInDemo;

public static class DemoMode
{
    private const int LoginsPerMinute = 30;

    /// <summary>Resets and fills the demo. Runs before the app accepts requests.</summary>
    public static async Task PrepareAsync(WebApplication app, DemoSettings settings)
    {
        using var scope = app.Services.CreateScope();
        await DemoReset.RunAsync(scope.ServiceProvider, CancellationToken.None);
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(settings.Password, CancellationToken.None);
        app.Logger.LogInformation("Demo data reset.");
    }

    /// <summary>
    /// Refuses <see cref="DisabledInDemo"/> endpoints and limits login attempts. The limit
    /// is for all visitors together: it replaces the account lockout, which would let one
    /// visitor lock out the others.
    /// </summary>
    public static void UseDemoRules(this WebApplication app)
    {
        var logins = new FixedWindowRateLimiter(new FixedWindowRateLimiterOptions
        {
            PermitLimit = LoginsPerMinute,
            Window = TimeSpan.FromMinutes(1),
        });
        app.Lifetime.ApplicationStopped.Register(logins.Dispose);

        app.Use(async (context, next) =>
        {
            if (context.GetEndpoint()?.Metadata.GetMetadata<DisabledInDemo>() is not null)
            {
                throw new ForbiddenException("demo.disabled", "This is switched off in the demo.");
            }

            if (context.Request.Path.StartsWithSegments("/api/auth/login"))
            {
                using var lease = logins.AttemptAcquire();
                if (!lease.IsAcquired)
                {
                    throw new ForbiddenException("demo.too_many_logins", "Too many login attempts; try again in a minute.");
                }
            }

            await next(context);
        });
    }
}
