using System.Globalization;
using MobileHomes.Application.Common;
using MobileHomes.Application.Residents;
using MobileHomes.Domain.Common;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Application.Import;

/// <summary>One person in the sheet. <see cref="Input"/> is null when the row has errors.</summary>
internal sealed record SheetPerson(int? LotNumber, string Name, string BillingText, ResidentInput? Input);

/// <summary>The resident spreadsheet: finds the columns by name and checks every cell.</summary>
internal sealed class ResidentSheet
{
    public const int MaxRows = 5000;

    private const string Lot = "ID";
    private const string FirstName = "Voornaam";
    private const string LastName = "Achternaam";
    private const string Email = "E-mail";
    private const string Phone1 = "Telefoonnummer 1";
    private const string Phone2 = "Telefoonnummer 2";
    private const string Phone3 = "Telefoonnummer 3";
    private const string AllPhones = "Alle telefoonnummers"; // repeats the three columns above
    private const string Street = "Straat";
    private const string HouseNumber = "Huisnummer";
    private const string PostalCode = "Postcode";
    private const string City = "Plaats";
    private const string Country = "Land";
    private const string Language = "Voorkeurstaal";
    private const string Billing = "Facturen ontvangen";
    private const string Remarks = "Opmerkingen";

    private static readonly string[] Required = [Lot, FirstName, LastName];

    /// <summary>Known columns with their maximum length (the database limits; null = checked elsewhere).</summary>
    private static readonly Dictionary<string, int?> Columns = new(StringComparer.OrdinalIgnoreCase)
    {
        [Lot] = null,
        [FirstName] = Resident.MaxNameLength,
        [LastName] = Resident.MaxNameLength,
        [Email] = 320,
        [Phone1] = null,
        [Phone2] = null,
        [Phone3] = null,
        [AllPhones] = null,
        [Street] = 200,
        [HouseNumber] = 20,
        [PostalCode] = 20,
        [City] = 100,
        [Country] = 100,
        [Language] = 50,
        [Billing] = null,
        [Remarks] = Resident.MaxRemarksLength,
    };

    private readonly Dictionary<string, int> _index = new(StringComparer.OrdinalIgnoreCase);
    private readonly int _width;

    public List<SheetPerson> People { get; } = [];
    public List<ImportRowError> Errors { get; } = [];
    public List<string> IgnoredColumns { get; } = [];

    public ResidentSheet(IReadOnlyList<CsvRow> rows)
    {
        var filled = rows.Where(r => !r.IsBlank).ToList();
        if (filled.Count < 2)
        {
            throw new ValidationException("import.empty", "The file has no rows below the header.");
        }

        if (filled.Count - 1 > MaxRows)
        {
            throw new ValidationException("import.too_many_rows", $"The file can have at most {MaxRows} rows.");
        }

        var header = filled[0].Cells;
        _width = header.Count;
        for (var i = 0; i < header.Count; i++)
        {
            var name = header[i].Replace("*", "").Trim();
            if (name.Length > 0 && (!Columns.ContainsKey(name) || !_index.TryAdd(name, i)))
            {
                IgnoredColumns.Add(name);
            }
        }

        if (Required.Any(c => !_index.ContainsKey(c)))
        {
            throw new ValidationException(
                "import.missing_columns", $"The columns {string.Join(", ", Required)} are required.");
        }

        People.AddRange(filled.Skip(1).Select(Read));
    }

    /// <summary>"Per post" and empty mean post; every other value is a form of e-mail.</summary>
    public static BillingPreference ToBilling(string text) =>
        text.Length == 0 || text.Equals("Per post", StringComparison.OrdinalIgnoreCase)
            ? BillingPreference.Post
            : BillingPreference.Online;

    private SheetPerson Read(CsvRow row)
    {
        var errorsBefore = Errors.Count;
        void Error(string column, string code) => Errors.Add(new ImportRowError(row.Number, column, code));
        string Cell(string column) =>
            _index.TryGetValue(column, out var i) && i < row.Cells.Count ? row.Cells[i].Trim() : "";

        int? lotNumber = int.TryParse(Cell(Lot), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0 ? n : null;
        if (lotNumber is null)
        {
            Error(Lot, "import.lot_number_invalid");
        }

        if (Cell(FirstName).Length == 0)
        {
            Error(FirstName, "resident.first_name_required");
        }

        if (Cell(LastName).Length == 0)
        {
            Error(LastName, "resident.last_name_required");
        }

        foreach (var (column, max) in Columns)
        {
            if (Cell(column).Length > max)
            {
                Error(column, "import.value_too_long");
            }
        }

        try
        {
            new Resident("-", "-").ChangeEmail(Cell(Email));
        }
        catch (DomainException ex)
        {
            Error(Email, ex.Code);
        }

        // Cells beyond the header mean the values have shifted into the wrong columns.
        if (row.Cells.Skip(_width).Any(c => !string.IsNullOrWhiteSpace(c)))
        {
            Error("", "import.too_many_cells");
        }

        var billing = Cell(Billing);
        var input = Errors.Count > errorsBefore
            ? null
            : new ResidentInput(
                Cell(FirstName),
                Cell(LastName),
                Cell(Email),
                new[] { Phone1, Phone2, Phone3 }.Select(p => new PhoneNumberDto(Cell(p), null)).ToList(),
                new AddressDto(Cell(Street), Cell(HouseNumber), Cell(PostalCode), Cell(City), Cell(Country)),
                Cell(Language),
                ToBilling(billing),
                Cell(Remarks));
        return new SheetPerson(lotNumber, $"{Cell(FirstName)} {Cell(LastName)}".Trim(), billing, input);
    }
}
