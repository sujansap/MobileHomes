using System.Text;

namespace MobileHomes.Application.Demo;

/// <summary>Writes a minimal one-page PDF, so the demo documents need no files in the repo.</summary>
internal static class DemoPdf
{
    /// <param name="lines">ASCII text; the first line is the title.</param>
    public static byte[] Create(params string[] lines)
    {
        var text = new StringBuilder("BT /F1 20 Tf 60 760 Td ");
        for (var i = 0; i < lines.Length; i++)
        {
            if (i == 1)
            {
                text.Append("/F1 12 Tf ");
            }

            var escaped = lines[i].Replace(@"\", @"\\").Replace("(", @"\(").Replace(")", @"\)");
            text.Append($"({escaped}) Tj 0 {(i == 0 ? -40 : -20)} Td ");
        }

        text.Append("ET");

        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {text.Length} >>\nstream\n{text}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        ];

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xref = pdf.Length;
        pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append($"{offset:D10} 00000 n \n");
        }

        pdf.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
