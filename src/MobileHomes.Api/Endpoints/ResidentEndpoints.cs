using MobileHomes.Application.Residents;

namespace MobileHomes.Api.Endpoints;

public static class ResidentEndpoints
{
    public static IEndpointRouteBuilder MapResidentEndpoints(this IEndpointRouteBuilder app)
    {
        var residents = app.MapGroup("/api/residents").WithTags("Residents");

        residents.MapGet("/", (ResidentService service, string? search, int? page, CancellationToken ct) =>
            service.SearchAsync(search, page, ct));

        residents.MapGet("/{id:guid}", (Guid id, ResidentService service, CancellationToken ct) =>
            service.GetAsync(id, ct));

        residents.MapPost("/", async (ResidentInput input, ResidentService service, CancellationToken ct) =>
        {
            var resident = await service.CreateAsync(input, ct);
            return Results.Created($"/api/residents/{resident.Id}", resident);
        });

        residents.MapPut("/{id:guid}", (Guid id, ResidentInput input, ResidentService service, CancellationToken ct) =>
            service.UpdateAsync(id, input, ct));

        return app;
    }
}
