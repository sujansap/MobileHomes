using System.Text;
using MobileHomes.Application.Common;
using MobileHomes.Application.Import;
using MobileHomes.Application.Lots;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Residents;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class ResidentImportServiceTests
{
    private const string Header =
        "ID;Voornaam *;Achternaam *;E-mail;Telefoonnummer 1;Telefoonnummer 2;Telefoonnummer 3;Alle telefoonnummers;"
        + "Straat;Huisnummer;Postcode;Plaats;Land;Voorkeurstaal;Facturen ontvangen;Opmerkingen";

    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateOnly Start = new(2026, 12, 13);
    private readonly TestHarness _t = new();

    private static byte[] File(params string[] rows) => Encoding.UTF8.GetBytes(string.Join("\r\n", [Header, .. rows]));

    private static byte[] Small(params string[] rows) =>
        Encoding.UTF8.GetBytes(string.Join("\n", ["ID;Voornaam;Achternaam", .. rows]));

    private Task<ImportResult> Import(byte[] file) => _t.ImportService.ImportAsync(file, Start, Ct);

    private Lot LotNumber(int number) => _t.Lots.Items.Single(l => l.Number == number);

    [Fact]
    public async Task All_columns_are_imported()
    {
        var result = await Import(File(
            "12;An;Peeters;an@test.local;+32 1;;+32 3;+32 1, +32 3;Kerkstraat;5 bus 2;2000;Antwerpen;België;Nederlands;Per post;Belt liever"));

        Assert.Equal((1, 1, 1), (result.ResidentCount, result.LotCount, result.NewLotCount));
        Assert.Empty(result.Errors);
        Assert.Empty(result.IgnoredColumns);
        var an = Assert.Single(_t.Residents.Items);
        Assert.Equal("An Peeters", an.FullName);
        Assert.Equal("an@test.local", an.Email);
        Assert.Equal(["+32 1", "+32 3"], an.PhoneNumbers.Select(p => p.Number));
        Assert.Equal(new Address("Kerkstraat", "5 bus 2", "2000", "Antwerpen", "België"), an.Address);
        Assert.Equal("Nederlands", an.PreferredLanguage);
        Assert.Equal("Belt liever", an.Remarks);
        var occupancy = LotNumber(12).CurrentOccupancy!;
        Assert.Equal(Start, occupancy.StartDate);
        Assert.Equal(GroundTenure.Unknown, occupancy.GroundTenure);
        Assert.Equal([an.Id], occupancy.ResidentIds);
    }

    [Theory]
    [InlineData("Per post", BillingPreference.Post)]
    [InlineData(" per POST ", BillingPreference.Post)]
    [InlineData("", BillingPreference.Post)]
    [InlineData("Per e-mail", BillingPreference.Online)]
    [InlineData("Digitaal (Peppol/Zoomit)", BillingPreference.Online)]
    public async Task Billing_values_are_translated(string text, BillingPreference expected)
    {
        var result = await Import(File($"1;An;Peeters;;;;;;;;;;;;{text};"));

        Assert.Equal(expected, Assert.Single(_t.Residents.Items).BillingPreference);
        Assert.Equal(new ImportBillingValue(text.Trim(), expected, 1), Assert.Single(result.BillingValues));
    }

    [Fact]
    public async Task Rows_with_the_same_id_share_the_lot()
    {
        var result = await Import(Small("7;An;Peeters", "8;Bo;Maes", "7;Jef;Claes"));

        Assert.Equal((3, 2), (result.ResidentCount, result.LotCount));
        Assert.Equal(2, LotNumber(7).CurrentOccupancy!.Residents.Count);
    }

    [Fact]
    public async Task Empty_lot_is_used_and_occupied_lot_is_never_changed()
    {
        var old = _t.AddResident("Oud", "Bewoner");
        _t.AddLot(1);
        var occupied = _t.AddLot(2, GroundTenure.Owned, old);

        var result = await Import(Small("1;An;Peeters", "2;Bo;Maes"));

        Assert.Equal((1, 1, 0), (result.ResidentCount, result.LotCount, result.NewLotCount));
        Assert.Equal(new ImportSkippedLot(2, "import.lot_occupied"), Assert.Single(result.SkippedLots));
        Assert.False(LotNumber(1).IsEmpty);
        Assert.Equal([old.Id], Assert.Single(occupied.Occupancies).ResidentIds);
    }

    [Fact]
    public async Task Importing_twice_adds_nothing()
    {
        var file = Small("1;An;Peeters", "2;Bo;Maes");
        await Import(file);

        var second = await Import(file);

        Assert.Equal(0, second.ResidentCount);
        Assert.Equal(2, second.SkippedLots.Count);
        Assert.Equal(2, _t.Residents.Items.Count);
        Assert.Equal(1, _t.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task A_bad_row_skips_its_whole_lot_but_not_the_others()
    {
        var result = await Import(Small("1;An;Peeters", "1;;Claes", "2;Bo;Maes", "x;Jef;Claes"));

        Assert.Equal(
            [new ImportRowError(3, "Voornaam", "resident.first_name_required"), new ImportRowError(5, "ID", "import.lot_number_invalid")],
            result.Errors);
        Assert.Equal(new ImportSkippedLot(1, "import.lot_has_errors"), Assert.Single(result.SkippedLots));
        Assert.Equal(2, Assert.Single(_t.Lots.Items).Number);
        Assert.Equal("Bo Maes", Assert.Single(_t.Residents.Items).FullName);
    }

    [Fact]
    public async Task Bad_email_long_value_and_shifted_cells_are_reported_with_their_column()
    {
        var longNumber = new string('9', 21);

        var result = await Import(File(
            "1;An;Peeters;geen-adres;;;;;;;;;;;;",
            $"2;Bo;Maes;;;;;;;{longNumber};;;;;;",
            "3;Jef;Claes;;;;;;;;;;;;;;verschoven"));

        Assert.Equal(
            [("E-mail", "resident.email_invalid"), ("Huisnummer", "import.value_too_long"), ("", "import.too_many_cells")],
            result.Errors.Select(e => (e.Column, e.Code)));
        Assert.Empty(_t.Residents.Items);
        Assert.Equal(0, _t.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Start_before_the_end_of_an_earlier_occupancy_skips_the_lot()
    {
        _t.AddLot(1, GroundTenure.Owned, _t.AddResident("Oud", "Bewoner")).EndOccupancy(Start.AddDays(1));

        var result = await Import(Small("1;An;Peeters"));

        Assert.Equal("occupancy.start_before_previous_end", Assert.Single(result.SkippedLots).Code);
        Assert.True(LotNumber(1).IsEmpty);
    }

    [Fact]
    public async Task Preview_reports_the_same_as_the_import_and_saves_nothing()
    {
        _t.AddLot(1);
        var file = Small("1;An;Peeters", "2;Bo;Maes", "3;an;peeters", "4;;x");

        var preview = await _t.ImportService.PreviewAsync(file, Start, Ct);

        Assert.Empty(_t.Residents.Items);
        Assert.True(Assert.Single(_t.Lots.Items).IsEmpty);
        Assert.Equal(0, _t.UnitOfWork.SaveCount);
        Assert.Equal("An Peeters", Assert.Single(preview.RepeatedNames));
        Assert.Equivalent(preview, await Import(file), strict: true);
    }

    [Fact]
    public async Task Columns_may_be_in_any_order_and_unknown_ones_are_listed()
    {
        var file = Encoding.UTF8.GetBytes("achternaam*,Kleur,VOORNAAM,id\nPeeters,rood,An,4");

        var result = await Import(file);

        Assert.Equal(["Kleur"], result.IgnoredColumns);
        Assert.Equal("An Peeters", Assert.Single(_t.Residents.Items).FullName);
        Assert.Equal(4, Assert.Single(_t.Lots.Items).Number);
    }

    [Fact]
    public async Task Unusable_files_are_refused()
    {
        async Task<string> CodeOf(byte[] file) => (await Assert.ThrowsAsync<ValidationException>(() => Import(file))).Code;

        Assert.Equal("import.file_required", await CodeOf([]));
        Assert.Equal("import.file_too_large", await CodeOf(new byte[ResidentImportService.MaxFileSizeBytes + 1]));
        Assert.Equal("import.empty", await CodeOf(Small()));
        Assert.Equal("import.missing_columns", await CodeOf(Encoding.UTF8.GetBytes("Voornaam;Achternaam\nAn;Peeters")));
        Assert.Equal("import.too_many_rows", await CodeOf(Small([.. Enumerable.Range(1, 5001).Select(i => $"{i};An;Peeters")])));
    }

    [Fact]
    public async Task Unknown_ground_can_be_filtered_and_corrected_but_not_chosen()
    {
        await Import(Small("1;An;Peeters"));
        _t.AddLot(2, GroundTenure.Rented, _t.AddResident("Bo", "Maes"));
        _t.AddLot(3);

        var unknown = await _t.LotService.SearchAsync(new LotQuery(Tenure: GroundTenure.Unknown), Ct);
        var start = await Assert.ThrowsAsync<ValidationException>(() => _t.LotService.StartOccupancyAsync(
            3, new NewOccupancyInput(Start, GroundTenure.Unknown, [_t.Residents.Items[0].Id], null), Ct));
        var change = await Assert.ThrowsAsync<ValidationException>(() =>
            _t.LotService.ChangeTenureAsync(1, new ChangeTenureInput(GroundTenure.Unknown), Ct));
        var corrected = await _t.LotService.ChangeTenureAsync(1, new ChangeTenureInput(GroundTenure.Rented), Ct);

        Assert.Equal(1, Assert.Single(unknown.Items).Number);
        Assert.Equal("occupancy.tenure_required", start.Code);
        Assert.Equal("occupancy.tenure_required", change.Code);
        Assert.Equal(GroundTenure.Rented, corrected.CurrentOccupancy!.GroundTenure);
    }
}
