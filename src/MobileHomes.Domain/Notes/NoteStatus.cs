namespace MobileHomes.Domain.Notes;

/// <summary>Follow-up state of a note. A note without status is informational.</summary>
public enum NoteStatus
{
    Open,
    InProgress,
    Resolved,
}
