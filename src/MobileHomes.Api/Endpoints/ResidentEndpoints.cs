using MobileHomes.Application.Residents;
using MobileHomes.Application.Users;

namespace MobileHomes.Api.Endpoints;

public static class ResidentEndpoints
{
    public static IEndpointRouteBuilder MapResidentEndpoints(this IEndpointRouteBuilder app)
    {
        var residents = app.MapGroup("/api/residents").WithTags("Residents");

        residents.MapGet("/", (ResidentService service, string? search, int? page, CancellationToken ct) =>
            service.SearchAsync(search, page, ct))
            .RequireAuthorization(Policies.CanRead);

        residents.MapGet("/{id:guid}", (Guid id, ResidentService service, CancellationToken ct) =>
            service.GetAsync(id, ct))
            .RequireAuthorization(Policies.CanRead);

        residents.MapPost("/", async (ResidentInput input, ResidentService service, CancellationToken ct) =>
        {
            var resident = await service.CreateAsync(input, ct);
            return Results.Created($"/api/residents/{resident.Id}", resident);
        }).RequireAuthorization(Policies.CanEdit);

        residents.MapPut("/{id:guid}", (Guid id, ResidentInput input, ResidentService service, CancellationToken ct) =>
            service.UpdateAsync(id, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        return app;
    }
}
