using System.Text;
using MobileHomes.Application.Common;

namespace MobileHomes.Application.Import;

/// <summary>One record of a CSV file. <see cref="Number"/> is the row number as the spreadsheet shows it.</summary>
public sealed record CsvRow(int Number, IReadOnlyList<string> Cells)
{
    public bool IsBlank => Cells.All(string.IsNullOrWhiteSpace);
}

/// <summary>
/// Small CSV parser for spreadsheets exported from Excel: detects the separator
/// (<c>;</c>, <c>,</c> or tab) from the first line and supports quoted cells with
/// separators, doubled quotes and line breaks.
/// </summary>
public static class CsvReader
{
    private static readonly char[] Separators = [';', ',', '\t'];

    /// <summary>UTF-8 (or UTF-16 with a byte order mark), else Windows-1252 for older Excel exports.</summary>
    public static string Decode(byte[] bytes)
    {
        if (bytes.AsSpan().StartsWith("PK\u0003\u0004"u8))
        {
            throw NotCsv("This is an .xlsx file, not CSV."); // .xlsx is a zip archive
        }

        if (bytes is [0xFF, 0xFE, ..])
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }

        string text;
        try
        {
            text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            text = CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(bytes);
        }

        return text.Contains('\0') ? throw NotCsv("The file is not a text file.") : text;
    }

    public static IReadOnlyList<CsvRow> Parse(string text)
    {
        var separator = DetectSeparator(text);
        var rows = new List<CsvRow>();
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;

        void EndCell()
        {
            cells.Add(cell.ToString());
            cell.Clear();
        }

        void EndRow()
        {
            EndCell();
            rows.Add(new CsvRow(rows.Count + 1, cells.ToArray()));
            cells.Clear();
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"')
                {
                    cell.Append(c);
                }
                else if (i + 1 < text.Length && text[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else
                {
                    quoted = false;
                }
            }
            else if (c == '"' && cell.Length == 0)
            {
                quoted = true;
            }
            else if (c == separator)
            {
                EndCell();
            }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                EndRow();
            }
            else
            {
                cell.Append(c);
            }
        }

        if (quoted)
        {
            // Without this check, everything after the quote would silently become one cell.
            throw NotCsv("A quoted cell is not closed.");
        }

        if (cell.Length > 0 || cells.Count > 0)
        {
            EndRow();
        }

        return rows;
    }

    private static char DetectSeparator(string text)
    {
        var end = text.AsSpan().TrimStart("\r\n").IndexOfAny('\r', '\n');
        var start = text.Length - text.AsSpan().TrimStart("\r\n").Length;
        var header = end < 0 ? text[start..] : text.Substring(start, end);
        return Separators.MaxBy(s => header.Count(c => c == s));
    }

    private static ValidationException NotCsv(string message) => new("import.not_csv", message);
}
