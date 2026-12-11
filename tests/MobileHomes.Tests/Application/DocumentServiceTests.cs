using MobileHomes.Application.Common;
using MobileHomes.Application.Documents;
using MobileHomes.Application.Users;
using MobileHomes.Domain.Lots;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class DocumentServiceTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly byte[] PdfBytes = [.. "%PDF-1.7 test"u8];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];
    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 9];
    private readonly TestHarness _t = new();

    public DocumentServiceTests()
    {
        _t.LogInAs(Roles.Staff, "staff@test.local");
        _t.AddLot(12);
    }

    private static UploadDocumentInput Upload(
        byte[] bytes, string name = "scan.pdf", Guid? typeId = null, string? newType = null, Guid? residentId = null) =>
        new(name, bytes.Length, new MemoryStream(bytes), typeId, newType, new DateOnly(2024, 3, 1), "Omschrijving", residentId);

    private async Task<DocumentDto> UploadAsync(Guid typeId, int lot = 12) =>
        await _t.DocumentService.UploadAsync(lot, Upload(PdfBytes, typeId: typeId), Ct);

    [Theory]
    [InlineData("pdf", "application/pdf")]
    [InlineData("jpeg", "image/jpeg")]
    [InlineData("png", "image/png")]
    public async Task Upload_detects_type_from_content_and_stores_file(string kind, string expected)
    {
        var bytes = kind switch { "pdf" => PdfBytes, "jpeg" => JpegBytes, _ => PngBytes };
        var type = _t.AddDocumentType("Brief");

        var result = await _t.DocumentService.UploadAsync(12, Upload(bytes, name: "bestand.bin", typeId: type.Id), Ct);

        Assert.Equal(expected, result.ContentType);
        Assert.Equal(12, result.LotNumber);
        Assert.Equal("bestand.bin", result.FileName);
        Assert.Equal("Brief", result.Type.Name);
        Assert.Equal("staff", result.UploadedBy.Name);
        var document = Assert.Single(_t.Documents.Items);
        Assert.Equal(bytes, _t.Storage.Files[document.StorageKey]);
    }

    [Fact]
    public async Task Renamed_executable_is_rejected_and_nothing_is_stored()
    {
        var type = _t.AddDocumentType("Brief");
        byte[] exe = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00];

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            _t.DocumentService.UploadAsync(12, Upload(exe, name: "contract.pdf", typeId: type.Id), Ct));

        Assert.Equal("document.file_type_not_allowed", ex.Code);
        Assert.Empty(_t.Storage.Files);
        Assert.Empty(_t.Documents.Items);
    }

    [Fact]
    public async Task Too_large_and_empty_files_are_rejected()
    {
        var type = _t.AddDocumentType("Brief");
        _t.DocumentSettings = new DocumentSettings(PdfBytes.Length - 1);

        var large = await Assert.ThrowsAsync<ValidationException>(() =>
            _t.DocumentService.UploadAsync(12, Upload(PdfBytes, typeId: type.Id), Ct));
        var empty = await Assert.ThrowsAsync<ValidationException>(() =>
            _t.DocumentService.UploadAsync(12, Upload([], typeId: type.Id), Ct));

        Assert.Equal("document.file_too_large", large.Code);
        Assert.Equal("document.file_required", empty.Code);
    }

    [Fact]
    public async Task New_type_name_reuses_existing_type_case_insensitively()
    {
        var contract = _t.AddDocumentType("Contract");

        var reused = await _t.DocumentService.UploadAsync(12, Upload(PdfBytes, newType: "contract"), Ct);
        var created = await _t.DocumentService.UploadAsync(12, Upload(PdfBytes, newType: "Foto"), Ct);

        Assert.Equal(contract.Id, reused.Type.Id);
        Assert.Equal("Foto", created.Type.Name);
        Assert.Equal(2, _t.DocumentTypes.Items.Count);
    }

    [Fact]
    public async Task Type_must_be_given_active_and_known()
    {
        var hidden = _t.AddDocumentType("Oud", active: false);

        var none = await Assert.ThrowsAsync<ValidationException>(() => _t.DocumentService.UploadAsync(12, Upload(PdfBytes), Ct));
        var hiddenEx = await Assert.ThrowsAsync<ValidationException>(() =>
            _t.DocumentService.UploadAsync(12, Upload(PdfBytes, typeId: hidden.Id), Ct));
        var unknown = await Assert.ThrowsAsync<NotFoundException>(() =>
            _t.DocumentService.UploadAsync(12, Upload(PdfBytes, typeId: Guid.NewGuid()), Ct));

        Assert.Equal("document_type.required", none.Code);
        Assert.Equal("document_type.hidden", hiddenEx.Code);
        Assert.Equal("document_type.not_found", unknown.Code);
        Assert.Empty(_t.Storage.Files);
    }

    [Fact]
    public async Task Unknown_lot_or_resident_is_not_found()
    {
        var type = _t.AddDocumentType("Brief");

        var lot = await Assert.ThrowsAsync<NotFoundException>(() =>
            _t.DocumentService.UploadAsync(99, Upload(PdfBytes, typeId: type.Id), Ct));
        var resident = await Assert.ThrowsAsync<NotFoundException>(() =>
            _t.DocumentService.UploadAsync(12, Upload(PdfBytes, typeId: type.Id, residentId: Guid.NewGuid()), Ct));

        Assert.Equal("lot.not_found", lot.Code);
        Assert.Equal("resident.not_found", resident.Code);
    }

    [Fact]
    public async Task File_is_removed_again_when_saving_the_record_fails()
    {
        var type = _t.AddDocumentType("Brief");
        _t.UnitOfWork.FailNextSave = new ConflictException("conflict.unique", "boom");

        await Assert.ThrowsAsync<ConflictException>(() => UploadAsync(type.Id));

        Assert.Empty(_t.Storage.Files);
    }

    [Fact]
    public async Task Helper_does_not_see_confidential_documents()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        var letter = _t.AddDocumentType("Brief");
        var id = _t.AddDocumentType("ID-kopie", confidential: true);
        await _t.DocumentService.UploadAsync(12, Upload(PdfBytes, typeId: letter.Id, residentId: anna.Id), Ct);
        var secret = await _t.DocumentService.UploadAsync(12, Upload(PdfBytes, typeId: id.Id, residentId: anna.Id), Ct);

        Assert.Equal(2, (await _t.DocumentService.ListForLotAsync(12, Ct)).Count);
        _t.LogInAs(Roles.Helper, "helper@test.local");

        var lotList = await _t.DocumentService.ListForLotAsync(12, Ct);
        var residentList = await _t.DocumentService.ListForResidentAsync(anna.Id, Ct);
        var open = await Assert.ThrowsAsync<NotFoundException>(() => _t.DocumentService.OpenFileAsync(secret.Id, Ct));

        Assert.Equal(["Brief"], lotList.Select(d => d.Type.Name));
        Assert.Equal(["Brief"], residentList.Select(d => d.Type.Name));
        Assert.Equal("document.not_found", open.Code);
    }

    [Fact]
    public async Task Open_file_returns_content_type_and_name()
    {
        var type = _t.AddDocumentType("Brief");
        var uploaded = await _t.DocumentService.UploadAsync(12, Upload(PdfBytes, name: "brief.pdf", typeId: type.Id), Ct);

        var file = await _t.DocumentService.OpenFileAsync(uploaded.Id, Ct);
        using var reader = new MemoryStream();
        await file.Content.CopyToAsync(reader);

        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal("brief.pdf", file.FileName);
        Assert.Equal(PdfBytes, reader.ToArray());
    }

    [Fact]
    public async Task List_for_lot_is_newest_first()
    {
        var type = _t.AddDocumentType("Brief");
        var first = await UploadAsync(type.Id);
        _t.Clock.UtcNow = _t.Clock.UtcNow.AddHours(1);
        var second = await UploadAsync(type.Id);

        var list = await _t.DocumentService.ListForLotAsync(12, Ct);

        Assert.Equal([second.Id, first.Id], list.Select(d => d.Id));
    }

    [Fact]
    public async Task Update_can_move_a_document_to_another_lot()
    {
        _t.AddLot(13);
        var type = _t.AddDocumentType("Brief");
        var uploaded = await UploadAsync(type.Id);

        var result = await _t.DocumentService.UpdateAsync(
            uploaded.Id, new UpdateDocumentInput(13, NewTypeName: "Contract", Description: "Verkeerd gearchiveerd"), Ct);

        Assert.Equal(13, result.LotNumber);
        Assert.Equal("Contract", result.Type.Name);
        Assert.Equal("Verkeerd gearchiveerd", result.Description);
        Assert.Null(result.DocumentDate);
        Assert.Empty(await _t.DocumentService.ListForLotAsync(12, Ct));
    }

    [Fact]
    public async Task Delete_removes_record_and_file()
    {
        var type = _t.AddDocumentType("Brief");
        var uploaded = await UploadAsync(type.Id);

        await _t.DocumentService.DeleteAsync(uploaded.Id, Ct);

        Assert.Empty(_t.Documents.Items);
        Assert.Empty(_t.Storage.Files);
    }

    [Fact]
    public async Task Lot_with_documents_cannot_be_deleted()
    {
        var type = _t.AddDocumentType("Brief");
        await UploadAsync(type.Id);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _t.LotService.DeleteAsync(12, Ct));

        Assert.Equal("lot.has_documents", ex.Code);
        Assert.Contains(_t.Lots.Items, l => l.Number == 12);
    }

    [Fact]
    public async Task List_for_unknown_lot_or_resident_is_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _t.DocumentService.ListForLotAsync(99, Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => _t.DocumentService.ListForResidentAsync(Guid.NewGuid(), Ct));
    }
}
