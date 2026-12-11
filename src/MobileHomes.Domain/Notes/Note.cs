using MobileHomes.Domain.Common;

namespace MobileHomes.Domain.Notes;

/// <summary>What a note is about; set on creation and when the note is edited.</summary>
public sealed record NoteContent(DateTimeOffset OccurredAt, Guid? LotId, Guid? ResidentId, Guid CategoryId, string Text);

/// <summary>
/// A logbook entry: a visit, call, complaint or message. Notes are never deleted;
/// they can be edited (last edit is recorded) or voided. The status changes only
/// on creation or through a follow-up, so every change is traceable.
/// </summary>
public sealed class Note
{
    public const int MaxTextLength = 4000;
    public const int MaxVoidReasonLength = 500;

    /// <summary>Allowed clock difference between browser and server for "now".</summary>
    private static readonly TimeSpan FutureTolerance = TimeSpan.FromMinutes(5);

    private readonly List<NoteFollowUp> _followUps = [];

    private Note() { }

    public Guid Id { get; private set; }

    /// <summary>When the contact or event happened; may be earlier than <see cref="CreatedAt"/>.</summary>
    public DateTimeOffset OccurredAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public string AuthorUserId { get; private set; } = "";
    public Guid? LotId { get; private set; }
    public Guid? ResidentId { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Text { get; private set; } = "";
    public NoteStatus? Status { get; private set; }
    public DateTimeOffset? EditedAt { get; private set; }
    public string? EditedByUserId { get; private set; }
    public DateTimeOffset? VoidedAt { get; private set; }
    public string? VoidedByUserId { get; private set; }
    public string? VoidReason { get; private set; }
    public IReadOnlyCollection<NoteFollowUp> FollowUps => _followUps;
    public bool IsVoid => VoidedAt is not null;

    public static Note Create(NoteContent content, NoteStatus? status, string authorUserId, DateTimeOffset now)
    {
        var note = new Note
        {
            Id = Guid.CreateVersion7(),
            CreatedAt = now,
            AuthorUserId = authorUserId,
            Status = status,
        };
        note.Apply(content, now);
        return note;
    }

    public void Edit(NoteContent content, string userId, DateTimeOffset now)
    {
        EnsureNotVoid();
        Apply(content, now);
        EditedAt = now;
        EditedByUserId = userId;
    }

    /// <summary>
    /// Adds a follow-up. <paramref name="newStatus"/> null (or equal to the current
    /// status) means no status change; a status can therefore never be cleared.
    /// </summary>
    public NoteFollowUp AddFollowUp(string? text, NoteStatus? newStatus, string userId, DateTimeOffset now)
    {
        EnsureNotVoid();
        text = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (newStatus == Status)
        {
            newStatus = null;
        }

        if (text is null && newStatus is null)
        {
            throw new DomainException("note.follow_up_empty", "A follow-up needs text or a status change.");
        }

        if (text is { Length: > MaxTextLength })
        {
            throw new DomainException("note.text_too_long", $"Text can be at most {MaxTextLength} characters.");
        }

        var followUp = new NoteFollowUp(now, userId, text, newStatus is null ? null : Status, newStatus);
        if (newStatus is not null)
        {
            Status = newStatus;
        }

        _followUps.Add(followUp);
        return followUp;
    }

    public void Void(string reason, string userId, DateTimeOffset now)
    {
        EnsureNotVoid();
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("note.void_reason_required", "Give a reason for voiding the note.");
        }

        reason = reason.Trim();
        if (reason.Length > MaxVoidReasonLength)
        {
            throw new DomainException("note.void_reason_too_long", $"The reason can be at most {MaxVoidReasonLength} characters.");
        }

        VoidedAt = now;
        VoidedByUserId = userId;
        VoidReason = reason;
    }

    private void Apply(NoteContent content, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(content.Text))
        {
            throw new DomainException("note.text_required", "A note needs text.");
        }

        var text = content.Text.Trim();
        if (text.Length > MaxTextLength)
        {
            throw new DomainException("note.text_too_long", $"Text can be at most {MaxTextLength} characters.");
        }

        if (content.OccurredAt > now + FutureTolerance)
        {
            throw new DomainException("note.date_in_future", "The date of contact cannot be in the future.");
        }

        OccurredAt = content.OccurredAt.ToUniversalTime(); // stored as UTC; shown in local time by the UI
        LotId = content.LotId;
        ResidentId = content.ResidentId;
        CategoryId = content.CategoryId;
        Text = text;
    }

    private void EnsureNotVoid()
    {
        if (IsVoid)
        {
            throw new DomainException("note.void", "This note is void and cannot be changed.");
        }
    }
}

/// <summary>A follow-up under a note, optionally changing its status.</summary>
public sealed class NoteFollowUp
{
    private NoteFollowUp() { }

    internal NoteFollowUp(DateTimeOffset createdAt, string authorUserId, string? text, NoteStatus? oldStatus, NoteStatus? newStatus)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = createdAt;
        AuthorUserId = authorUserId;
        Text = text;
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }

    public Guid Id { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string AuthorUserId { get; private set; } = "";
    public string? Text { get; private set; }
    public NoteStatus? OldStatus { get; private set; }
    public NoteStatus? NewStatus { get; private set; }
}
