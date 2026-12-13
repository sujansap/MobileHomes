using MobileHomes.Api.Demo;
using MobileHomes.Application.Users;

namespace MobileHomes.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var users = app.MapGroup("/api/users").WithTags("Users").RequireAuthorization(Policies.CanEdit);

        users.MapGet("/", (UserService service, CancellationToken ct) => service.ListAsync(ct));

        var changes = users.MapGroup("").WithMetadata(new DisabledInDemo());

        changes.MapPost("/", async (CreateUserInput input, UserService service, CancellationToken ct) =>
        {
            var user = await service.CreateAsync(input, ct);
            return Results.Created($"/api/users/{user.Id}", user);
        });

        changes.MapPut("/{id}", (string id, UpdateUserInput input, UserService service, CancellationToken ct) =>
            service.UpdateAsync(id, input, ct));

        changes.MapPost("/{id}/reset-password", (string id, ResetPasswordInput input, UserService service, CancellationToken ct) =>
            service.ResetPasswordAsync(id, input, ct));

        changes.MapPost("/{id}/deactivate", (string id, UserService service, CancellationToken ct) =>
            service.DeactivateAsync(id, ct));

        changes.MapPost("/{id}/activate", (string id, UserService service, CancellationToken ct) =>
            service.ActivateAsync(id, ct));

        return app;
    }
}
