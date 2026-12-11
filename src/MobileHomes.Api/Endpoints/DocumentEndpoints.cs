using System.Globalization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;
using MobileHomes.Application.Common;
using MobileHomes.Application.Documents;
using MobileHomes.Application.Users;

namespace MobileHomes.Api.Endpoints;

public static class DocumentEndpoints
{
    /// <summary>Room for the multipart boundaries and the other form fields next to the file.</summary>
    private const long FormOverheadBytes = 1024 * 1024;

    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/lots/{number:int}/documents", (int number, DocumentService service, CancellationToken ct) =>
            service.ListForLotAsync(number, ct))
            .WithTags("Documents")
            .RequireAuthorization(Policies.CanRead);

        // The form is read by hand (not bound as IFormFile), so the size limit can follow
        // configuration. CSRF: the auth cookie is SameSite=Strict, as for the JSON endpoints.
        app.MapPost("/api/lots/{number:int}/documents", async (
            int number, HttpRequest request, DocumentService service, DocumentSettings settings, CancellationToken ct) =>
        {
            var form = await ReadFormAsync(request, settings, ct);
            var file = form.Files.GetFile("file");
            if (file is null)
            {
                throw new ValidationException("document.file_required", "Choose a file.");
            }

            await using var content = file.OpenReadStream();
            var document = await service.UploadAsync(
                number,
                new UploadDocumentInput(
                    file.FileName,
                    file.Length,
                    content,
                    ParseGuid(form["typeId"]),
                    form["newTypeName"].ToString(),
                    ParseDate(form["documentDate"]),
                    form["description"].ToString(),
                    ParseGuid(form["residentId"])),
                ct);
            return Results.Created($"/api/documents/{document.Id}", document);
        })
            .WithTags("Documents")
            .RequireAuthorization(Policies.CanEdit);

        app.MapGet("/api/residents/{id:guid}/documents", (Guid id, DocumentService service, CancellationToken ct) =>
            service.ListForResidentAsync(id, ct))
            .WithTags("Documents")
            .RequireAuthorization(Policies.CanRead);

        var documents = app.MapGroup("/api/documents").WithTags("Documents");

        documents.MapGet("/{id:guid}/file", async (
            Guid id, bool? download, HttpResponse response, DocumentService service, CancellationToken ct) =>
        {
            var file = await service.OpenFileAsync(id, ct);
            var disposition = new ContentDispositionHeaderValue(download == true ? "attachment" : "inline");
            disposition.SetHttpFileName(file.FileName);
            response.Headers.ContentDisposition = disposition.ToString();
            response.Headers.XContentTypeOptions = "nosniff";
            response.Headers.CacheControl = "private, no-store";
            return Results.File(file.Content, file.ContentType, enableRangeProcessing: true);
        }).RequireAuthorization(Policies.CanRead);

        documents.MapPut("/{id:guid}", (Guid id, UpdateDocumentInput input, DocumentService service, CancellationToken ct) =>
            service.UpdateAsync(id, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        documents.MapDelete("/{id:guid}", async (Guid id, DocumentService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.CanEdit);

        var types = app.MapGroup("/api/document-types").WithTags("Documents");

        types.MapGet("/", (DocumentTypeService service, bool? includeHidden, CancellationToken ct) =>
            service.ListAsync(includeHidden ?? false, ct))
            .RequireAuthorization(Policies.CanRead);

        types.MapPost("/", (CreateDocumentTypeInput input, DocumentTypeService service, CancellationToken ct) =>
            service.CreateAsync(input, ct))
            .RequireAuthorization(Policies.CanEdit);

        types.MapPut("/{id:guid}", (Guid id, UpdateDocumentTypeInput input, DocumentTypeService service, CancellationToken ct) =>
            service.UpdateAsync(id, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        return app;
    }

    private static async Task<IFormCollection> ReadFormAsync(HttpRequest request, DocumentSettings settings, CancellationToken ct)
    {
        if (!request.HasFormContentType)
        {
            throw new ValidationException("document.file_required", "Send the file as multipart/form-data.");
        }

        var limit = settings.MaxFileSizeBytes + FormOverheadBytes;
        if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
        {
            bodySize.MaxRequestBodySize = limit;
        }

        try
        {
            return await request.ReadFormAsync(new FormOptions { MultipartBodyLengthLimit = limit }, ct);
        }
        catch (Exception ex) when (ex is InvalidDataException
            || ex is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge })
        {
            throw new ValidationException("document.file_too_large", "The file is too large.");
        }
    }

    private static Guid? ParseGuid(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null
        : Guid.TryParse(value, out var id) ? id
        : throw new ValidationException("request.invalid", $"'{value}' is not a valid id.");

    private static DateOnly? ParseDate(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null
        : DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date
        : throw new ValidationException("request.invalid", $"'{value}' is not a valid date (yyyy-MM-dd).");
}
