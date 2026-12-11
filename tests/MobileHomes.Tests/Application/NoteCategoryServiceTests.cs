using MobileHomes.Application.Common;
using MobileHomes.Application.Notes;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class NoteCategoryServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly TestHarness _t = new();

    [Fact]
    public async Task List_hides_hidden_categories_unless_asked_sorted_by_name()
    {
        _t.AddCategory("Vraag");
        _t.AddCategory("Klacht");
        _t.AddCategory("Oud", active: false);

        var active = await _t.NoteCategoryService.ListAsync(includeHidden: false, Ct);
        var all = await _t.NoteCategoryService.ListAsync(includeHidden: true, Ct);

        Assert.Equal(["Klacht", "Vraag"], active.Select(c => c.Name));
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task Create_returns_existing_category_with_same_name()
    {
        var klacht = _t.AddCategory("Klacht");

        var result = await _t.NoteCategoryService.CreateAsync(new CreateCategoryInput("klacht"), Ct);

        Assert.Equal(klacht.Id, result.Id);
        Assert.Single(_t.Categories.Items);
    }

    [Fact]
    public async Task Create_with_name_of_hidden_category_shows_it_again()
    {
        var old = _t.AddCategory("Oud", active: false);

        var result = await _t.NoteCategoryService.CreateAsync(new CreateCategoryInput("Oud"), Ct);

        Assert.Equal(old.Id, result.Id);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task Rename_and_hide()
    {
        var klacht = _t.AddCategory("Klacht");

        var result = await _t.NoteCategoryService.UpdateAsync(klacht.Id, new UpdateCategoryInput("Klachten", false), Ct);

        Assert.Equal("Klachten", result.Name);
        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task Rename_to_an_existing_name_is_a_conflict()
    {
        _t.AddCategory("Vraag");
        var klacht = _t.AddCategory("Klacht");

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => _t.NoteCategoryService.UpdateAsync(klacht.Id, new UpdateCategoryInput("VRAAG", true), Ct));

        Assert.Equal("category.name_taken", ex.Code);
    }

    [Fact]
    public async Task Changing_only_the_case_of_the_own_name_is_allowed()
    {
        var klacht = _t.AddCategory("klacht");

        var result = await _t.NoteCategoryService.UpdateAsync(klacht.Id, new UpdateCategoryInput("Klacht", true), Ct);

        Assert.Equal("Klacht", result.Name);
    }

    [Fact]
    public async Task Unknown_category_is_not_found()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => _t.NoteCategoryService.UpdateAsync(Guid.NewGuid(), new UpdateCategoryInput("x", true), Ct));

        Assert.Equal("category.not_found", ex.Code);
    }
}
