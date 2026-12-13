using System.Globalization;
using Microsoft.AspNetCore.Http.Features;
using MobileHomes.Application.Common;

namespace MobileHomes.Api.Endpoints;

/// <summary>
/// Reads multipart forms by hand (not bound as IFormFile), so each endpoint sets its own
/// size limit. CSRF: the auth cookie is SameSite=Strict, as for the JSON endpoints.
/// </summary>
internal static class UploadForm
{
    /// <summary>Room for the multipart boundaries and the other form fields next to the file.</summary>
    private const long OverheadBytes = 1024 * 1024;

    /// <param name="errorPrefix">Prefix of the error codes <c>.file_required</c> and <c>.file_too_large</c>.</param>
    public static async Task<(IFormCollection Form, IFormFile File)> ReadAsync(
        HttpRequest request, long maxFileBytes, string errorPrefix, CancellationToken ct)
    {
        if (!request.HasFormContentType)
        {
            throw new ValidationException($"{errorPrefix}.file_required", "Send the file as multipart/form-data.");
        }

        var limit = maxFileBytes + OverheadBytes;
        if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
        {
            bodySize.MaxRequestBodySize = limit;
        }

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(new FormOptions { MultipartBodyLengthLimit = limit }, ct);
        }
        catch (Exception ex) when (ex is InvalidDataException
            || ex is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge })
        {
            throw new ValidationException($"{errorPrefix}.file_too_large", "The file is too large.");
        }

        var file = form.Files.GetFile("file")
            ?? throw new ValidationException($"{errorPrefix}.file_required", "Choose a file.");
        return (form, file);
    }

    public static DateOnly? ParseDate(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null
        : DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date
        : throw new ValidationException("request.invalid", $"'{value}' is not a valid date (yyyy-MM-dd).");
}
