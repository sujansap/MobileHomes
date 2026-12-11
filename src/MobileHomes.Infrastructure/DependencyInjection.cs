using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MobileHomes.Application.Common;
using MobileHomes.Application.Users;
using MobileHomes.Infrastructure.Files;
using MobileHomes.Infrastructure.Identity;
using MobileHomes.Infrastructure.Persistence;

namespace MobileHomes.Infrastructure;

public static class DependencyInjection
{
    /// <param name="fileStorageRoot">Absolute folder for uploaded files.</param>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, string fileStorageRoot)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ILotRepository, LotRepository>();
        services.AddScoped<IResidentRepository, ResidentRepository>();
        services.AddScoped<INoteRepository, NoteRepository>();
        services.AddScoped<INoteCategoryRepository, NoteCategoryRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IDocumentTypeRepository, DocumentTypeRepository>();
        services.AddSingleton(new FileStorageOptions(fileStorageRoot));
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IQueryRunner, EfQueryRunner>();
        services.AddScoped<IIdentityService, IdentityService>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }

    /// <summary>
    /// Identity with the MobileHomes rules: email as user name, passwords of at least
    /// 12 characters without composition rules, lockout after 5 failures for 15 minutes.
    /// The caller adds the sign-in manager.
    /// </summary>
    public static IdentityBuilder AddInfrastructureIdentity(this IServiceCollection services) =>
        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = UserService.MinPasswordLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>();
}
