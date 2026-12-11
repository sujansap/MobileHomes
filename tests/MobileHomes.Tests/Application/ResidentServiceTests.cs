using MobileHomes.Application.Common;
using MobileHomes.Application.Residents;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Residents;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class ResidentServiceTests
{
    private readonly TestHarness _t = new();
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Theory]
    [InlineData("anna")]
    [InlineData("de vries")]
    [InlineData("Anna de")]
    [InlineData("ANNA@EXAMPLE")]
    [InlineData("0612")]
    public async Task Search_matches_name_email_and_phone(string search)
    {
        _t.AddResident("Anna", "de Vries", "anna@example.nl", "0612345678");
        _t.AddResident("Cor", "Bakker", "cor@example.nl", "0201234567");

        var result = await _t.ResidentService.SearchAsync(search, null, Ct);

        Assert.Equal("Anna", Assert.Single(result.Items).FirstName);
    }

    [Fact]
    public async Task List_is_sorted_by_last_name()
    {
        _t.AddResident("Anna", "de Vries");
        _t.AddResident("Cor", "Bakker");

        var result = await _t.ResidentService.SearchAsync(null, null, Ct);

        Assert.Equal(["Bakker", "de Vries"], result.Items.Select(r => r.LastName));
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task Create_with_only_a_name()
    {
        var detail = await _t.ResidentService.CreateAsync(new ResidentInput("Anna", "de Vries"), Ct);

        Assert.Equal("Anna", detail.FirstName);
        Assert.Empty(detail.PhoneNumbers);
        Assert.Null(detail.BillingPreference);
        Assert.Single(_t.Residents.Items);
        Assert.Equal(1, _t.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Update_replaces_all_details()
    {
        var anna = _t.AddResident("Anna", "de Vries", "anna@example.nl", "0612345678");

        var detail = await _t.ResidentService.UpdateAsync(anna.Id, new ResidentInput(
            "Anna",
            "Jansen-de Vries",
            Email: null,
            PhoneNumbers: [new("0687654321", "mobiel"), new("  ", null)],
            Address: new("Dorpsstraat", "1", "1234 AB", "Ergens", "Nederland"),
            PreferredLanguage: "Duits",
            BillingPreference: BillingPreference.Post,
            Remarks: "Sleutel bij buren"), Ct);

        Assert.Equal("Jansen-de Vries", detail.LastName);
        Assert.Null(detail.Email);
        Assert.Equal([new PhoneNumberDto("0687654321", "mobiel")], detail.PhoneNumbers);
        Assert.Equal("Nederland", detail.Address.Country);
        Assert.Equal(BillingPreference.Post, detail.BillingPreference);
        Assert.Equal("Sleutel bij buren", detail.Remarks);
    }

    [Fact]
    public async Task Detail_lists_current_and_past_lots_current_first()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        var cor = _t.AddResident("Cor", "Bakker");
        var lot12 = _t.AddLot(12, GroundTenure.Owned, anna);
        lot12.StartOccupancy(new DateOnly(2025, 1, 1), GroundTenure.Owned, [cor.Id]);
        _t.AddLot(446, GroundTenure.Rented, anna);

        var detail = await _t.ResidentService.GetAsync(anna.Id, Ct);

        Assert.Equal([446, 12], detail.Lots.Select(l => l.LotNumber));
        Assert.Null(detail.Lots[0].EndDate);
        Assert.Equal(new DateOnly(2025, 1, 1), detail.Lots[1].EndDate);
    }

    [Fact]
    public async Task Unknown_resident_is_not_found()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _t.ResidentService.GetAsync(Guid.NewGuid(), Ct));

        Assert.Equal("resident.not_found", ex.Code);
    }
}
