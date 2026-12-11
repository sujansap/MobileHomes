using MobileHomes.Domain.Common;
using MobileHomes.Domain.Notes;

namespace MobileHomes.Tests.Domain;

public class NoteTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Category = Guid.NewGuid();

    private static NoteContent Content(string text = "Vraag over factuur", DateTimeOffset? occurredAt = null) =>
        new(occurredAt ?? Now, null, null, Category, text);

    private static string CodeOf(Action act) => Assert.Throws<DomainException>(act).Code;

    [Fact]
    public void Create_trims_text_and_records_author_and_time()
    {
        var note = Note.Create(Content("  Klacht over geluid  "), NoteStatus.Open, "u1", Now);

        Assert.Equal("Klacht over geluid", note.Text);
        Assert.Equal("u1", note.AuthorUserId);
        Assert.Equal(Now, note.CreatedAt);
        Assert.Equal(NoteStatus.Open, note.Status);
        Assert.False(note.IsVoid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Text_is_required(string text) =>
        Assert.Equal("note.text_required", CodeOf(() => Note.Create(Content(text), null, "u1", Now)));

    [Fact]
    public void Text_longer_than_limit_is_rejected() =>
        Assert.Equal(
            "note.text_too_long",
            CodeOf(() => Note.Create(Content(new string('x', Note.MaxTextLength + 1)), null, "u1", Now)));

    [Fact]
    public void Earlier_date_of_contact_is_allowed()
    {
        var yesterday = Now.AddDays(-1);

        var note = Note.Create(Content(occurredAt: yesterday), null, "u1", Now);

        Assert.Equal(yesterday, note.OccurredAt);
        Assert.Equal(Now, note.CreatedAt);
    }

    [Fact]
    public void Date_of_contact_is_stored_as_utc()
    {
        var local = new DateTimeOffset(2026, 12, 11, 9, 30, 0, TimeSpan.FromHours(1));

        var note = Note.Create(Content(occurredAt: local), null, "u1", Now);

        Assert.Equal(TimeSpan.Zero, note.OccurredAt.Offset);
        Assert.Equal(local, note.OccurredAt);
    }

    [Fact]
    public void Date_in_the_future_is_rejected_beyond_small_tolerance()
    {
        Note.Create(Content(occurredAt: Now.AddMinutes(4)), null, "u1", Now); // clock skew is fine

        Assert.Equal(
            "note.date_in_future",
            CodeOf(() => Note.Create(Content(occurredAt: Now.AddHours(1)), null, "u1", Now)));
    }

    [Fact]
    public void Follow_up_with_status_change_records_old_and_new()
    {
        var note = Note.Create(Content(), NoteStatus.Open, "u1", Now);

        var followUp = note.AddFollowUp("Teruggebeld", NoteStatus.Resolved, "u2", Now.AddHours(1));

        Assert.Equal(NoteStatus.Resolved, note.Status);
        Assert.Equal(NoteStatus.Open, followUp.OldStatus);
        Assert.Equal(NoteStatus.Resolved, followUp.NewStatus);
        Assert.Equal("u2", followUp.AuthorUserId);
        Assert.Single(note.FollowUps);
    }

    [Fact]
    public void Informational_note_can_get_a_status_through_a_follow_up()
    {
        var note = Note.Create(Content(), null, "u1", Now);

        var followUp = note.AddFollowUp(null, NoteStatus.Open, "u1", Now);

        Assert.Equal(NoteStatus.Open, note.Status);
        Assert.Null(followUp.OldStatus);
        Assert.Null(followUp.Text);
    }

    [Fact]
    public void Follow_up_without_status_keeps_the_status()
    {
        var note = Note.Create(Content(), NoteStatus.InProgress, "u1", Now);

        var followUp = note.AddFollowUp("Nog geen reactie", null, "u1", Now);

        Assert.Equal(NoteStatus.InProgress, note.Status);
        Assert.Null(followUp.NewStatus);
        Assert.Null(followUp.OldStatus);
    }

    [Fact]
    public void Follow_up_needs_text_or_a_real_status_change()
    {
        var note = Note.Create(Content(), NoteStatus.Open, "u1", Now);

        Assert.Equal("note.follow_up_empty", CodeOf(() => note.AddFollowUp("  ", null, "u1", Now)));
        Assert.Equal("note.follow_up_empty", CodeOf(() => note.AddFollowUp(null, NoteStatus.Open, "u1", Now)));
    }

    [Fact]
    public void Edit_records_editor_and_time()
    {
        var note = Note.Create(Content(), null, "u1", Now);
        var newCategory = Guid.NewGuid();
        var lot = Guid.NewGuid();

        note.Edit(new NoteContent(Now.AddDays(-2), lot, null, newCategory, "Gecorrigeerd"), "u2", Now.AddHours(1));

        Assert.Equal("Gecorrigeerd", note.Text);
        Assert.Equal(lot, note.LotId);
        Assert.Equal(newCategory, note.CategoryId);
        Assert.Equal("u2", note.EditedByUserId);
        Assert.Equal(Now.AddHours(1), note.EditedAt);
        Assert.Equal("u1", note.AuthorUserId);
    }

    [Fact]
    public void Void_requires_a_reason()
    {
        var note = Note.Create(Content(), null, "u1", Now);

        Assert.Equal("note.void_reason_required", CodeOf(() => note.Void(" ", "u2", Now)));
        Assert.False(note.IsVoid);
    }

    [Fact]
    public void Void_note_is_read_only()
    {
        var note = Note.Create(Content(), NoteStatus.Open, "u1", Now);
        note.Void("Dubbel ingevoerd", "u2", Now);

        Assert.True(note.IsVoid);
        Assert.Equal("Dubbel ingevoerd", note.VoidReason);
        Assert.Equal("note.void", CodeOf(() => note.Edit(Content("x"), "u1", Now)));
        Assert.Equal("note.void", CodeOf(() => note.AddFollowUp("x", null, "u1", Now)));
        Assert.Equal("note.void", CodeOf(() => note.Void("nog eens", "u2", Now)));
    }

    [Fact]
    public void Category_name_is_trimmed_normalized_and_required()
    {
        var category = new NoteCategory("  Klacht ");

        Assert.Equal("Klacht", category.Name);
        Assert.Equal("KLACHT", category.NormalizedName);
        Assert.True(category.IsActive);
        Assert.Equal("category.name_required", CodeOf(() => new NoteCategory(" ")));
    }

    [Fact]
    public void Category_can_be_renamed_hidden_and_shown()
    {
        var category = new NoteCategory("Klacht");

        category.Rename("Klachten");
        category.Hide();
        Assert.False(category.IsActive);
        category.Show();

        Assert.Equal("KLACHTEN", category.NormalizedName);
        Assert.True(category.IsActive);
    }
}
