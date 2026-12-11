using MobileHomes.Application.Common;
using MobileHomes.Application.Notes;
using MobileHomes.Application.Users;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class NoteServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly TestHarness _t = new();
    private readonly NoteCategory _klacht;

    public NoteServiceTests()
    {
        _t.LogInAs(Roles.Staff, "staf@park.nl");
        _klacht = _t.AddCategory("Klacht");
    }

    private Task<NoteDetail> Write(string text, int? lot = null, Guid? resident = null, NoteStatus? status = null,
        DateTimeOffset? occurredAt = null, Guid? category = null) =>
        _t.NoteService.CreateAsync(
            new CreateNoteInput(text, category ?? _klacht.Id, null, occurredAt, lot, resident, status), Ct);

    private async Task<string> CodeOfAsync(Func<Task> act) => (await Assert.ThrowsAnyAsync<Exception>(act)) switch
    {
        AppException e => e.Code,
        MobileHomes.Domain.Common.DomainException e => e.Code,
        var e => e.GetType().Name,
    };

    [Fact]
    public async Task Create_links_lot_resident_and_category_and_resolves_names()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(446, GroundTenure.Rented, anna);

        var note = await Write("Vraag over factuur", lot: 446, resident: anna.Id, status: NoteStatus.Open);

        Assert.Equal(446, note.LotNumber);
        Assert.Equal("Anna", note.Resident!.FirstName);
        Assert.Equal("Klacht", note.Category.Name);
        Assert.Equal("staf", note.Author.Name);
        Assert.Equal(_t.Clock.UtcNow, note.OccurredAt);
        Assert.Equal(NoteStatus.Open, note.Status);
        Assert.True(note.CanEdit);
        Assert.True(note.CanVoid);
        Assert.Equal(1, _t.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Unknown_lot_resident_or_category_is_not_found()
    {
        Assert.Equal("lot.not_found", await CodeOfAsync(() => Write("x", lot: 999)));
        Assert.Equal("resident.not_found", await CodeOfAsync(() => Write("x", resident: Guid.NewGuid())));
        Assert.Equal("category.not_found", await CodeOfAsync(() => Write("x", category: Guid.NewGuid())));
        Assert.Empty(_t.Notes.Items);
    }

    [Fact]
    public async Task Hidden_category_cannot_be_chosen()
    {
        var old = _t.AddCategory("Oud", active: false);

        Assert.Equal("category.hidden", await CodeOfAsync(() => Write("x", category: old.Id)));
    }

    [Fact]
    public async Task Category_or_new_name_is_required_but_not_both()
    {
        Assert.Equal("category.required", await CodeOfAsync(() =>
            _t.NoteService.CreateAsync(new CreateNoteInput("x"), Ct)));
        Assert.Equal("category.required", await CodeOfAsync(() =>
            _t.NoteService.CreateAsync(new CreateNoteInput("x", _klacht.Id, "Nieuw"), Ct)));
    }

    [Fact]
    public async Task New_category_name_reuses_existing_case_insensitively()
    {
        var note = await _t.NoteService.CreateAsync(new CreateNoteInput("x", NewCategoryName: " KLACHT "), Ct);

        Assert.Equal(_klacht.Id, note.Category.Id);
        Assert.Single(_t.Categories.Items);
    }

    [Fact]
    public async Task New_category_name_creates_a_category()
    {
        var note = await _t.NoteService.CreateAsync(new CreateNoteInput("x", NewCategoryName: "Vraag factuur"), Ct);

        Assert.Equal("Vraag factuur", note.Category.Name);
        Assert.Equal(2, _t.Categories.Items.Count);
    }

    [Fact]
    public async Task Helper_edits_own_note_but_not_another()
    {
        var staffNote = await Write("Van medewerker");
        _t.LogInAs(Roles.Helper, "hulp@park.nl");
        var ownNote = await Write("Van hulp");
        var edit = new EditNoteInput(_t.Clock.UtcNow, "Aangepast", _klacht.Id);

        var edited = await _t.NoteService.EditAsync(ownNote.Id, edit, Ct);
        Assert.Equal("Aangepast", edited.Text);
        Assert.Equal("hulp", edited.EditedBy!.Name);

        Assert.Equal("note.edit_forbidden", await CodeOfAsync(() => _t.NoteService.EditAsync(staffNote.Id, edit, Ct)));
        var other = await _t.NoteService.GetAsync(staffNote.Id, Ct);
        Assert.False(other.CanEdit);
        Assert.False(other.CanVoid);
    }

    [Fact]
    public async Task Staff_can_edit_a_helpers_note()
    {
        var staff = _t.Identity.Users.Single();
        _t.LogInAs(Roles.Helper, "hulp@park.nl");
        var helperNote = await Write("Van hulp");
        _t.CurrentUser.Id = staff.Id;
        _t.CurrentUser.Role = Roles.Staff;

        var edited = await _t.NoteService.EditAsync(
            helperNote.Id, new EditNoteInput(_t.Clock.UtcNow, "Door medewerker", _klacht.Id), Ct);

        Assert.Equal("Door medewerker", edited.Text);
        Assert.Equal("hulp", edited.Author.Name);
        Assert.Equal("staf", edited.EditedBy!.Name);
    }

    [Fact]
    public async Task Helper_can_follow_up_and_change_status_on_another_note()
    {
        var note = await Write("Lekkage", status: NoteStatus.Open);
        _t.LogInAs(Roles.Helper, "hulp@park.nl");

        var updated = await _t.NoteService.AddFollowUpAsync(note.Id, new FollowUpInput("Gerepareerd", NoteStatus.Resolved), Ct);

        Assert.Equal(NoteStatus.Resolved, updated.Status);
        var followUp = Assert.Single(updated.FollowUps);
        Assert.Equal("hulp", followUp.Author.Name);
        Assert.Equal(NoteStatus.Open, followUp.OldStatus);
    }

    [Fact]
    public async Task Void_hides_note_from_list_unless_asked()
    {
        var note = await Write("Dubbel");
        await Write("Blijft");

        var voided = await _t.NoteService.VoidAsync(note.Id, new VoidNoteInput("Dubbel ingevoerd"), Ct);

        Assert.NotNull(voided.VoidedAt);
        Assert.False(voided.CanEdit);
        Assert.Equal(["Blijft"], (await _t.NoteService.SearchAsync(new NoteQuery(), Ct)).Items.Select(i => i.TextPreview));
        Assert.Equal(2, (await _t.NoteService.SearchAsync(new NoteQuery(IncludeVoided: true), Ct)).TotalCount);
    }

    [Fact]
    public async Task Search_filters_by_lot_general_category_and_resident()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(12);
        _t.AddLot(446);
        var vraag = _t.AddCategory("Vraag");
        await Write("Op 12", lot: 12);
        await Write("Op 446 door Anna", lot: 446, resident: anna.Id, category: vraag.Id);
        await Write("Algemeen");

        async Task<string[]> Texts(NoteQuery q) =>
            (await _t.NoteService.SearchAsync(q, Ct)).Items.Select(i => i.TextPreview).Order().ToArray();

        Assert.Equal(["Op 12"], await Texts(new NoteQuery(Lot: 12)));
        Assert.Empty(await Texts(new NoteQuery(Lot: 999)));
        Assert.Equal(["Algemeen"], await Texts(new NoteQuery(General: true)));
        Assert.Equal(["Op 446 door Anna"], await Texts(new NoteQuery(CategoryId: vraag.Id)));
        Assert.Equal(["Op 446 door Anna"], await Texts(new NoteQuery(ResidentId: anna.Id)));
    }

    [Fact]
    public async Task Search_filters_by_status_and_open_items()
    {
        await Write("Info");
        await Write("Open", status: NoteStatus.Open);
        await Write("Bezig", status: NoteStatus.InProgress);
        await Write("Klaar", status: NoteStatus.Resolved);

        async Task<string[]> Texts(NoteStatusFilter f) =>
            (await _t.NoteService.SearchAsync(new NoteQuery(Status: f), Ct)).Items.Select(i => i.TextPreview).Order().ToArray();

        Assert.Equal(["Bezig", "Open"], await Texts(NoteStatusFilter.OpenItems));
        Assert.Equal(["Info"], await Texts(NoteStatusFilter.None));
        Assert.Equal(["Klaar"], await Texts(NoteStatusFilter.Resolved));
    }

    [Fact]
    public async Task Search_by_text_and_date_range_newest_first()
    {
        var now = _t.Clock.UtcNow;
        await Write("Factuur te hoog", occurredAt: now.AddDays(-10));
        await Write("Vraag over FACTUUR", occurredAt: now.AddDays(-1));
        await Write("Geluidsoverlast", occurredAt: now.AddDays(-1));

        var byText = await _t.NoteService.SearchAsync(new NoteQuery(Search: "factuur"), Ct);
        var lastWeek = await _t.NoteService.SearchAsync(new NoteQuery(From: now.AddDays(-7), To: now), Ct);

        Assert.Equal(["Vraag over FACTUUR", "Factuur te hoog"], byText.Items.Select(i => i.TextPreview));
        Assert.Equal(2, lastWeek.TotalCount);
    }

    [Fact]
    public async Task List_item_shows_preview_follow_up_count_and_names()
    {
        var note = await Write("Eerste regel\nTweede regel", status: NoteStatus.Open);
        await _t.NoteService.AddFollowUpAsync(note.Id, new FollowUpInput("Gebeld"), Ct);

        var item = Assert.Single((await _t.NoteService.SearchAsync(new NoteQuery(), Ct)).Items);

        Assert.Equal("Eerste regel", item.TextPreview);
        Assert.Equal(1, item.FollowUpCount);
        Assert.Equal("staf", item.AuthorName);
        Assert.Equal("Klacht", item.CategoryName);
    }

    [Fact]
    public async Task Lot_with_notes_cannot_be_deleted()
    {
        _t.AddLot(446);
        await Write("Over 446", lot: 446);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _t.LotService.DeleteAsync(446, Ct));

        Assert.Equal("lot.has_notes", ex.Code);
    }
}
