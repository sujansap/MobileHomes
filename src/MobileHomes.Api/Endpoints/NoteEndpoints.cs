using MobileHomes.Application.Notes;
using MobileHomes.Application.Users;

namespace MobileHomes.Api.Endpoints;

public static class NoteEndpoints
{
    public static IEndpointRouteBuilder MapNoteEndpoints(this IEndpointRouteBuilder app)
    {
        var notes = app.MapGroup("/api/notes").WithTags("Notes");

        notes.MapGet("/", (
            NoteService service,
            string? search,
            int? lot,
            Guid? residentId,
            Guid? categoryId,
            NoteStatusFilter? status,
            DateTimeOffset? from,
            DateTimeOffset? to,
            bool? general,
            bool? includeVoided,
            int? page,
            CancellationToken ct) =>
            service.SearchAsync(
                new NoteQuery(search, lot, residentId, categoryId, status, from, to, general ?? false, includeVoided ?? false, page),
                ct))
            .RequireAuthorization(Policies.CanRead);

        notes.MapGet("/{id:guid}", (Guid id, NoteService service, CancellationToken ct) => service.GetAsync(id, ct))
            .RequireAuthorization(Policies.CanRead);

        notes.MapPost("/", async (CreateNoteInput input, NoteService service, CancellationToken ct) =>
        {
            var note = await service.CreateAsync(input, ct);
            return Results.Created($"/api/notes/{note.Id}", note);
        }).RequireAuthorization(Policies.CanWriteNotes);

        notes.MapPut("/{id:guid}", (Guid id, EditNoteInput input, NoteService service, CancellationToken ct) =>
            service.EditAsync(id, input, ct))
            .RequireAuthorization(Policies.CanWriteNotes);

        notes.MapPost("/{id:guid}/follow-ups", (Guid id, FollowUpInput input, NoteService service, CancellationToken ct) =>
            service.AddFollowUpAsync(id, input, ct))
            .RequireAuthorization(Policies.CanWriteNotes);

        notes.MapPost("/{id:guid}/void", (Guid id, VoidNoteInput input, NoteService service, CancellationToken ct) =>
            service.VoidAsync(id, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        var categories = app.MapGroup("/api/note-categories").WithTags("Notes");

        categories.MapGet("/", (NoteCategoryService service, bool? includeHidden, CancellationToken ct) =>
            service.ListAsync(includeHidden ?? false, ct))
            .RequireAuthorization(Policies.CanRead);

        categories.MapPost("/", (CreateCategoryInput input, NoteCategoryService service, CancellationToken ct) =>
            service.CreateAsync(input, ct))
            .RequireAuthorization(Policies.CanWriteNotes);

        categories.MapPut("/{id:guid}", (Guid id, UpdateCategoryInput input, NoteCategoryService service, CancellationToken ct) =>
            service.UpdateAsync(id, input, ct))
            .RequireAuthorization(Policies.CanEdit);

        return app;
    }
}
