using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using MobileHomes.Application.Common;

namespace MobileHomes.Infrastructure.Files;

/// <summary>
/// Stores files in a folder on the server (config <c>FileStorage:RootPath</c>). The
/// folder must not be served statically; files are only reachable through the API.
/// Back it up together with the database.
/// </summary>
internal sealed partial class LocalFileStorage(FileStorageOptions options, ILogger<LocalFileStorage> logger) : IFileStorage
{
    public async Task SaveAsync(string key, Stream content, CancellationToken ct)
    {
        var path = PathFor(key);
        Directory.CreateDirectory(options.RootPath);

        // Write to a temporary file first, so a half-written upload never looks like a stored file.
        var temp = path + ".uploading";
        try
        {
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                await content.CopyToAsync(file, ct);
            }

            File.Move(temp, path);
        }
        catch
        {
            TryDelete(temp);
            throw;
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken ct)
    {
        var path = PathFor(key);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        TryDelete(PathFor(key));
        return Task.CompletedTask;
    }

    private void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not delete stored file {Path}; it is left behind.", path);
        }
    }

    private string PathFor(string key) =>
        SafeKey().IsMatch(key)
            ? Path.Combine(options.RootPath, key)
            : throw new ArgumentException("Storage keys may only contain letters, digits and dashes.", nameof(key));

    [GeneratedRegex("^[A-Za-z0-9-]{1,100}$")]
    private static partial Regex SafeKey();
}

/// <param name="RootPath">Absolute folder for stored files.</param>
public sealed record FileStorageOptions(string RootPath);
