using MobileHomes.Domain.Common;
using MobileHomes.Domain.Documents;

namespace MobileHomes.Tests.Domain;

public class DocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Lot = Guid.NewGuid();
    private static readonly Guid Type = Guid.NewGuid();

    private static DocumentDetails Details(string? description = null) => new(Lot, null, Type, null, description);

    private static StoredFile File(string name = "contract.pdf", long size = 100) =>
        new(name, "application/pdf", size, "key1");

    private static string CodeOf(Action act) => Assert.Throws<DomainException>(act).Code;

    [Fact]
    public void Create_records_file_uploader_and_utc_time()
    {
        var local = new DateTimeOffset(2026, 12, 11, 11, 0, 0, TimeSpan.FromHours(1));

        var document = Document.Create(Details("  Huurcontract  "), File(), "u1", local);

        Assert.Equal("contract.pdf", document.FileName);
        Assert.Equal("key1", document.StorageKey);
        Assert.Equal(100, document.SizeBytes);
        Assert.Equal("u1", document.UploadedByUserId);
        Assert.Equal(TimeSpan.Zero, document.UploadedAt.Offset);
        Assert.Equal(Now, document.UploadedAt);
        Assert.Equal("Huurcontract", document.Description);
    }

    [Theory]
    [InlineData(@"C:\Users\anna\Scans\contract.pdf", "contract.pdf")]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData("map/brief 2024.pdf", "brief 2024.pdf")]
    [InlineData("  foto.jpg  ", "foto.jpg")]
    public void File_name_loses_folder_parts(string input, string expected) =>
        Assert.Equal(expected, Document.CleanFileName(input));

    [Fact]
    public void Long_file_name_is_shortened_keeping_the_extension()
    {
        var name = Document.CleanFileName(new string('a', 300) + ".pdf");

        Assert.Equal(Document.MaxFileNameLength, name.Length);
        Assert.EndsWith(".pdf", name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("map/")]
    [InlineData("..")]
    public void Empty_file_name_is_rejected(string name) =>
        Assert.Equal("document.file_name_required", CodeOf(() => Document.CleanFileName(name)));

    [Fact]
    public void Empty_file_is_rejected() =>
        Assert.Equal("document.file_required", CodeOf(() => Document.Create(Details(), File(size: 0), "u1", Now)));

    [Fact]
    public void Description_is_limited()
    {
        var tooLong = new string('x', Document.MaxDescriptionLength + 1);

        Assert.Equal("document.description_too_long", CodeOf(() => Document.Create(Details(tooLong), File(), "u1", Now)));
    }

    [Fact]
    public void Update_changes_details_but_not_the_file()
    {
        var document = Document.Create(Details(), File(), "u1", Now);
        var otherLot = Guid.NewGuid();
        var resident = Guid.NewGuid();

        document.Update(new DocumentDetails(otherLot, resident, Type, new DateOnly(2020, 5, 1), " "));

        Assert.Equal(otherLot, document.LotId);
        Assert.Equal(resident, document.ResidentId);
        Assert.Equal(new DateOnly(2020, 5, 1), document.DocumentDate);
        Assert.Null(document.Description);
        Assert.Equal("key1", document.StorageKey);
    }

    [Fact]
    public void Document_type_rename_hide_and_confidential()
    {
        var type = new DocumentType("  ID-kopie ");

        Assert.Equal("ID-kopie", type.Name);
        Assert.Equal("ID-KOPIE", type.NormalizedName);
        Assert.True(type.IsActive);
        Assert.False(type.IsConfidential);

        type.SetConfidential(true);
        type.Hide();
        type.Rename("Identiteitsbewijs");

        Assert.True(type.IsConfidential);
        Assert.False(type.IsActive);
        Assert.Equal("IDENTITEITSBEWIJS", type.NormalizedName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Document_type_needs_a_name(string name) =>
        Assert.Equal("document_type.name_required", CodeOf(() => new DocumentType(name)));
}
