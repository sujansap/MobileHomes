using MobileHomes.Application.Common;
using MobileHomes.Application.Documents;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class DocumentTypeServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly TestHarness _t = new();

    [Fact]
    public async Task List_hides_hidden_types_unless_asked_sorted_by_name()
    {
        _t.AddDocumentType("Foto");
        _t.AddDocumentType("Contract");
        _t.AddDocumentType("Oud", active: false);

        var active = await _t.DocumentTypeService.ListAsync(includeHidden: false, Ct);
        var all = await _t.DocumentTypeService.ListAsync(includeHidden: true, Ct);

        Assert.Equal(["Contract", "Foto"], active.Select(t => t.Name));
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task Create_new_type_can_be_confidential()
    {
        var result = await _t.DocumentTypeService.CreateAsync(new CreateDocumentTypeInput("ID-kopie", IsConfidential: true), Ct);

        Assert.True(result.IsConfidential);
        Assert.Single(_t.DocumentTypes.Items);
    }

    [Fact]
    public async Task Create_with_existing_name_returns_it_and_keeps_its_flag()
    {
        var id = _t.AddDocumentType("ID-kopie", confidential: true, active: false);

        var result = await _t.DocumentTypeService.CreateAsync(new CreateDocumentTypeInput("id-KOPIE"), Ct);

        Assert.Equal(id.Id, result.Id);
        Assert.True(result.IsConfidential);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task Update_renames_hides_and_marks_confidential()
    {
        var type = _t.AddDocumentType("ID");

        var result = await _t.DocumentTypeService.UpdateAsync(type.Id, new UpdateDocumentTypeInput("ID-kopie", false, true), Ct);

        Assert.Equal("ID-kopie", result.Name);
        Assert.False(result.IsActive);
        Assert.True(result.IsConfidential);
    }

    [Fact]
    public async Task Rename_to_an_existing_name_is_a_conflict()
    {
        _t.AddDocumentType("Contract");
        var foto = _t.AddDocumentType("Foto");

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            _t.DocumentTypeService.UpdateAsync(foto.Id, new UpdateDocumentTypeInput("CONTRACT", true, false), Ct));

        Assert.Equal("document_type.name_taken", ex.Code);
    }

    [Fact]
    public async Task Update_unknown_type_is_not_found()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() =>
            _t.DocumentTypeService.UpdateAsync(Guid.NewGuid(), new UpdateDocumentTypeInput("X", true, false), Ct));

        Assert.Equal("document_type.not_found", ex.Code);
    }
}
