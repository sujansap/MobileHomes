using MobileHomes.Application.Residents;
using MobileHomes.Domain.Notes;

namespace MobileHomes.Application.Notes;

/// <summary>Status filter for the logbook. <see cref="OpenItems"/> = Open or InProgress.</summary>
public enum NoteStatusFilter
{
    None,
    Open,
    InProgress,
    Resolved,
    OpenItems,
}

/// <param name="From">Inclusive lower bound on the date of contact.</param>
/// <param name="To">Exclusive upper bound on the date of contact.</param>
/// <param name="General">Only notes without a lot.</param>
public sealed record NoteQuery(
    string? Search = null,
    int? Lot = null,
    Guid? ResidentId = null,
    Guid? CategoryId = null,
    NoteStatusFilter? Status = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    bool General = false,
    bool IncludeVoided = false,
    int? Page = null);

public sealed record NoteListItem(
    Guid Id,
    DateTimeOffset OccurredAt,
    int? LotNumber,
    ResidentSummary? Resident,
    string CategoryName,
    NoteStatus? Status,
    string TextPreview,
    string AuthorName,
    int FollowUpCount,
    bool IsEdited,
    bool IsVoid);

public sealed record CategoryRef(Guid Id, string Name);

public sealed record UserRef(string Id, string Name);

public sealed record FollowUpDto(
    Guid Id,
    DateTimeOffset CreatedAt,
    UserRef Author,
    string? Text,
    NoteStatus? OldStatus,
    NoteStatus? NewStatus);

public sealed record NoteDetail(
    Guid Id,
    DateTimeOffset OccurredAt,
    DateTimeOffset CreatedAt,
    int? LotNumber,
    ResidentSummary? Resident,
    CategoryRef Category,
    string Text,
    NoteStatus? Status,
    UserRef Author,
    DateTimeOffset? EditedAt,
    UserRef? EditedBy,
    DateTimeOffset? VoidedAt,
    UserRef? VoidedBy,
    string? VoidReason,
    IReadOnlyList<FollowUpDto> FollowUps,
    bool CanEdit,
    bool CanVoid);

/// <summary>Give either <see cref="CategoryId"/> or <see cref="NewCategoryName"/>.</summary>
public sealed record CreateNoteInput(
    string Text,
    Guid? CategoryId = null,
    string? NewCategoryName = null,
    DateTimeOffset? OccurredAt = null,
    int? LotNumber = null,
    Guid? ResidentId = null,
    NoteStatus? Status = null);

public sealed record EditNoteInput(
    DateTimeOffset OccurredAt,
    string Text,
    Guid? CategoryId = null,
    string? NewCategoryName = null,
    int? LotNumber = null,
    Guid? ResidentId = null);

public sealed record FollowUpInput(string? Text = null, NoteStatus? Status = null);

public sealed record VoidNoteInput(string Reason);

public sealed record NoteCategoryDto(Guid Id, string Name, bool IsActive);

public sealed record CreateCategoryInput(string Name);

public sealed record UpdateCategoryInput(string Name, bool IsActive);
