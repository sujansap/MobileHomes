using MobileHomes.Application.Lots;
using MobileHomes.Application.Users;
using MobileHomes.Domain.Lots;

namespace MobileHomes.Api.Endpoints;

public static class LotEndpoints
{
    public static IEndpointRouteBuilder MapLotEndpoints(this IEndpointRouteBuilder app)
    {
        var lots = app.MapGroup("/api/lots").WithTags("Lots");

        lots.MapGet("/", (LotService service, string? search, LotStatus? status, GroundTenure? tenure, int? page, CancellationToken ct) =>
            service.SearchAsync(new LotQuery(search, status, tenure, page), ct))
            .RequireAuthorization(Policies.CanRead);

        lots.MapGet("/{number:int}", (int number, LotService service, CancellationToken ct) =>
            service.GetAsync(number, ct))
            .RequireAuthorization(Policies.CanRead);

        lots.MapPost("/", async (CreateLotInput input, LotService service, CancellationToken ct) =>
        {
            var lot = await service.CreateAsync(input, ct);
            return Results.Created($"/api/lots/{lot.Number}", lot);
        }).RequireAuthorization(Policies.CanEdit);

        lots.MapPost("/range", (CreateLotRangeInput input, LotService service, CancellationToken ct) =>
            service.CreateRangeAsync(input, ct))
            .RequireAuthorization(Policies.CanEdit);

        lots.MapDelete("/{number:int}", async (int number, LotService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(number, ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.CanEdit);

        lots.MapPost("/{number:int}/occupancies", (int number, NewOccupancyInput input, LotService service, CancellationToken ct) =>
            service.StartOccupancyAsync(number, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        lots.MapPost("/{number:int}/occupancy/end", (int number, EndOccupancyInput input, LotService service, CancellationToken ct) =>
            service.EndOccupancyAsync(number, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        lots.MapPut("/{number:int}/occupancy/tenure", (int number, ChangeTenureInput input, LotService service, CancellationToken ct) =>
            service.ChangeTenureAsync(number, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        lots.MapPost("/{number:int}/occupancy/residents", (int number, AddResidentInput input, LotService service, CancellationToken ct) =>
            service.AddResidentAsync(number, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        lots.MapDelete("/{number:int}/occupancy/residents/{residentId:guid}", (int number, Guid residentId, LotService service, CancellationToken ct) =>
            service.RemoveResidentAsync(number, residentId, ct))
            .RequireAuthorization(Policies.CanEdit);

        return app;
    }
}
