using MobileHomes.Api.Demo;
using MobileHomes.Application.Common;
using MobileHomes.Application.Import;
using MobileHomes.Application.Users;

namespace MobileHomes.Api.Endpoints;

public static class ImportEndpoints
{
    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder app)
    {
        var import = app.MapGroup("/api/import").WithTags("Import")
            .RequireAuthorization(Policies.CanEdit)
            .WithMetadata(new DisabledInDemo());

        import.MapPost("/residents/preview", async (HttpRequest request, ResidentImportService service, CancellationToken ct) =>
        {
            var (file, startDate) = await ReadAsync(request, ct);
            return await service.PreviewAsync(file, startDate, ct);
        });

        import.MapPost("/residents", async (HttpRequest request, ResidentImportService service, CancellationToken ct) =>
        {
            var (file, startDate) = await ReadAsync(request, ct);
            return await service.ImportAsync(file, startDate, ct);
        });

        return app;
    }

    private static async Task<(byte[] File, DateOnly StartDate)> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        var (form, file) = await UploadForm.ReadAsync(request, ResidentImportService.MaxFileSizeBytes, "import", ct);
        var startDate = UploadForm.ParseDate(form["startDate"])
            ?? throw new ValidationException("request.invalid", "A start date is required.");

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        return (buffer.ToArray(), startDate);
    }
}
