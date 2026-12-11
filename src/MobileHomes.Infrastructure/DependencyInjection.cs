using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MobileHomes.Application.Common;
using MobileHomes.Infrastructure.Persistence;

namespace MobileHomes.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ILotRepository, LotRepository>();
        services.AddScoped<IResidentRepository, ResidentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IQueryRunner, EfQueryRunner>();
        return services;
    }
}
