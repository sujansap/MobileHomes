using System.Text;
using MobileHomes.Application.Common;
using MobileHomes.Application.Import;

namespace MobileHomes.Tests.Application;

public class CsvReaderTests
{
    [Theory]
    [InlineData("a;b;c\n1;2,5;3")]
    [InlineData("a,b,c\n1,\"2,5\",3")]
    [InlineData("a\tb\tc\r\n1\t2,5\t3\r\n")]
    public void Separator_is_detected(string text)
    {
        var rows = CsvReader.Parse(text);

        Assert.Equal(2, rows.Count);
        Assert.Equal(["1", "2,5", "3"], rows[1].Cells);
    }

    [Fact]
    public void Quoted_cells_keep_separators_quotes_and_line_breaks_and_rows_keep_their_number()
    {
        var rows = CsvReader.Parse("a;b\r\n\"x;y\";\"zegt \"\"hoi\"\"\r\nregel 2\"\r\n;\r\n5;6");

        Assert.Equal(["x;y", "zegt \"hoi\"\r\nregel 2"], rows[1].Cells);
        Assert.True(rows[2].IsBlank);
        Assert.Equal(4, rows[3].Number);
    }

    [Fact]
    public void Utf8_with_mark_windows_1252_and_utf16_are_decoded()
    {
        var windows = CodePagesEncodingProvider.Instance.GetEncoding(1252)!;

        Assert.Equal("André", CsvReader.Decode([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("André")]));
        Assert.Equal("André €", CsvReader.Decode(windows.GetBytes("André €")));
        Assert.Equal("André", CsvReader.Decode([0xFF, 0xFE, .. Encoding.Unicode.GetBytes("André")]));
    }

    [Fact]
    public void Xlsx_binary_and_unclosed_quote_are_refused()
    {
        Assert.Equal("import.not_csv", Assert.Throws<ValidationException>(() => CsvReader.Decode([0x50, 0x4B, 3, 4, 0])).Code);
        Assert.Equal("import.not_csv", Assert.Throws<ValidationException>(() => CsvReader.Decode([65, 0, 66])).Code);
        Assert.Equal("import.not_csv", Assert.Throws<ValidationException>(() => CsvReader.Parse("a;b\n\"x;y\n1;2")).Code);
    }
}
