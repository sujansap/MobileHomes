using Microsoft.Net.Http.Headers;
using MobileHomes.Api.Demo;
using MobileHomes.Application.Common;
using MobileHomes.Application.Documents;
using MobileHomes.Application.Users;

namespace MobileHomes.Api.Endpoints;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/lots/{number:int}/documents", (int number, DocumentService service, CancellationToken ct) =>
            service.ListForLotAsync(number, ct))
            .WithTags("Documents")
            .RequireAuthorization(Policies.CanRead);

        app.MapPost("/api/lots/{number:int}/documents", async (
            int number, HttpRequest request, DocumentService service, DocumentSettings settings, CancellationToken ct) =>
        {
            var (form, file) = await UploadForm.ReadAsync(request, settings.MaxFileSizeBytes, "document", ct);
            await using var content = file.OpenReadStream();
            var document = await service.UploadAsync(
                number,
                new UploadDocumentInput(
                    file.FileName,
                    file.Length,
                    content,
                    ParseGuid(form["typeId"]),
                    form["newTypeName"].ToString(),
                    UploadForm.ParseDate(form["documentDate"]),
                    form["description"].ToString(),
                    ParseGuid(form["residentId"])),
                ct);
            return Results.Created($"/api/documents/{document.Id}", document);
        })
            .WithTags("Documents")
            .RequireAuthorization(Policies.CanEdit)
            .WithMetadata(new DisabledInDemo());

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

    private static Guid? ParseGuid(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null
        : Guid.TryParse(value, out var id) ? id
        : throw new ValidationException("request.invalid", $"'{value}' is not a valid id.");
}
