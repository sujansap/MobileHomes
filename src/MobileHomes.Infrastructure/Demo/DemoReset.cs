using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MobileHomes.Infrastructure.Files;
using MobileHomes.Infrastructure.Persistence;
using Npgsql;

namespace MobileHomes.Infrastructure.Demo;

/// <summary>
/// DELETES ALL DATA, for the online demo. The only code that empties tables, so it
/// checks for itself that it is not looking at a real database or documents folder.
/// </summary>
public static class DemoReset
{
    public const string DatabaseSuffix = "_demo";
    public const string FilesFolderName = "mobilehomes-demo-files";

    private const string RolesTable = "AspNetRoles"; // fixed rows, inserted by a migration

    /// <summary>Applies migrations, then empties the database and the documents folder.</summary>
    public static async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var files = services.GetRequiredService<FileStorageOptions>().RootPath;
        EnsureDemoTargets(db.Database.GetConnectionString(), files);

        await db.Database.MigrateAsync(ct);

        // From the model, so tables of later features are included. Names come from code, not from input.
        var tables = db.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .Where(t => t is not null and not RolesTable)
            .Distinct()
            .Select(t => $"\"{t}\"");
        var sql = $"TRUNCATE TABLE {string.Join(", ", tables)}";
        await db.Database.ExecuteSqlRawAsync(sql, ct);

        if (Directory.Exists(files))
        {
            Directory.Delete(files, recursive: true);
        }
    }

    /// <summary>Throws unless both the database and the folder are clearly meant for the demo.</summary>
    public static void EnsureDemoTargets(string? connectionString, string filesPath)
    {
        var database = new NpgsqlConnectionStringBuilder(connectionString).Database;
        if (database?.EndsWith(DatabaseSuffix, StringComparison.Ordinal) != true)
        {
            throw new InvalidOperationException(
                $"Demo mode deletes all data, so it only runs on a database whose name ends in '{DatabaseSuffix}' (found '{database}').");
        }

        if (Path.GetFileName(filesPath) != FilesFolderName)
        {
            throw new InvalidOperationException($"Demo mode only empties a folder named '{FilesFolderName}' (found '{filesPath}').");
        }
    }
}
