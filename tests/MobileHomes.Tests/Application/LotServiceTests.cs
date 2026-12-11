using MobileHomes.Application.Common;
using MobileHomes.Application.Lots;
using MobileHomes.Application.Residents;
using MobileHomes.Domain.Lots;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class LotServiceTests
{
    private readonly TestHarness _t = new();
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Creating_a_lot_with_an_existing_number_is_a_conflict()
    {
        _t.AddLot(446);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _t.LotService.CreateAsync(new(446), Ct));

        Assert.Equal("lot.number_taken", ex.Code);
        Assert.Single(_t.Lots.Items);
    }

    [Fact]
    public async Task Creating_a_lot_returns_an_empty_lot()
    {
        var lot = await _t.LotService.CreateAsync(new(12), Ct);

        Assert.Equal(12, lot.Number);
        Assert.Equal(LotStatus.Empty, lot.Status);
        Assert.Equal(1, _t.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Range_creates_missing_lots_and_skips_existing()
    {
        _t.AddLot(3);
        _t.AddLot(5);

        var result = await _t.LotService.CreateRangeAsync(new(1, 10), Ct);

        Assert.Equal(new CreateLotRangeResult(Created: 8, Skipped: 2), result);
        Assert.Equal(Enumerable.Range(1, 10), _t.Lots.Items.Select(l => l.Number).Order());
    }

    [Theory]
    [InlineData(10, 1, "lot.range_invalid")]
    [InlineData(0, 5, "lot.range_invalid")]
    [InlineData(1, 2001, "lot.range_too_large")]
    public async Task Invalid_ranges_are_rejected(int from, int to, string code)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _t.LotService.CreateRangeAsync(new(from, to), Ct));

        Assert.Equal(code, ex.Code);
        Assert.Empty(_t.Lots.Items);
    }

    [Fact]
    public async Task Range_of_exactly_the_maximum_is_allowed()
    {
        var result = await _t.LotService.CreateRangeAsync(new(1, LotService.MaxRangeSize), Ct);

        Assert.Equal(LotService.MaxRangeSize, result.Created);
    }

    [Fact]
    public async Task Deleting_a_lot_with_history_is_a_conflict()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(446, GroundTenure.Owned, anna);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _t.LotService.DeleteAsync(446, Ct));

        Assert.Equal("lot.has_history", ex.Code);
    }

    [Fact]
    public async Task Deleting_a_never_occupied_lot_removes_it()
    {
        _t.AddLot(446);

        await _t.LotService.DeleteAsync(446, Ct);

        Assert.Empty(_t.Lots.Items);
    }

    [Fact]
    public async Task Unknown_lot_is_not_found()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _t.LotService.GetAsync(999, Ct));

        Assert.Equal("lot.not_found", ex.Code);
    }

    [Fact]
    public async Task New_occupancy_with_existing_and_new_residents_saves_both()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(446);

        var lot = await _t.LotService.StartOccupancyAsync(446, new NewOccupancyInput(
            new DateOnly(2024, 4, 1),
            GroundTenure.Rented,
            ResidentIds: [anna.Id],
            NewResidents: [new ResidentInput("Bram", "de Vries", Email: "bram@example.nl")]), Ct);

        Assert.Equal(LotStatus.Occupied, lot.Status);
        Assert.Equal(["Anna", "Bram"], lot.CurrentOccupancy!.Residents.Select(r => r.FirstName));
        Assert.Equal(2, _t.Residents.Items.Count);
        Assert.Equal("bram@example.nl", _t.Residents.Items.Single(r => r.FirstName == "Bram").Email);
        Assert.Equal(1, _t.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Change_of_owner_moves_previous_occupancy_to_history()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(446, GroundTenure.Rented, anna);

        var lot = await _t.LotService.StartOccupancyAsync(446, new NewOccupancyInput(
            new DateOnly(2025, 6, 1),
            GroundTenure.Owned,
            NewResidents: [new ResidentInput("Cor", "Bakker")]), Ct);

        Assert.Equal("Cor", Assert.Single(lot.CurrentOccupancy!.Residents).FirstName);
        var past = Assert.Single(lot.History);
        Assert.Equal(new DateOnly(2025, 6, 1), past.EndDate);
        Assert.Equal("Anna", Assert.Single(past.Residents).FirstName);
    }

    [Fact]
    public async Task Unknown_resident_id_is_not_found_and_nothing_is_saved()
    {
        _t.AddLot(446);

        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _t.LotService.StartOccupancyAsync(
            446, new NewOccupancyInput(new DateOnly(2024, 1, 1), GroundTenure.Owned, ResidentIds: [Guid.NewGuid()]), Ct));

        Assert.Equal("resident.not_found", ex.Code);
        Assert.True(_t.Lots.Items.Single().IsEmpty);
        Assert.Equal(0, _t.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task Invalid_new_resident_adds_nothing()
    {
        _t.AddLot(446);

        await Assert.ThrowsAsync<MobileHomes.Domain.Common.DomainException>(() => _t.LotService.StartOccupancyAsync(
            446,
            new NewOccupancyInput(new DateOnly(2024, 1, 1), GroundTenure.Owned, NewResidents: [new ResidentInput("", "X")]),
            Ct));

        Assert.Empty(_t.Residents.Items);
        Assert.True(_t.Lots.Items.Single().IsEmpty);
    }

    [Fact]
    public async Task Adding_a_new_partner_creates_the_resident()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(446, GroundTenure.Owned, anna);

        var lot = await _t.LotService.AddResidentAsync(
            446, new AddResidentInput(NewResident: new ResidentInput("Bram", "de Vries")), Ct);

        Assert.Equal(["Anna", "Bram"], lot.CurrentOccupancy!.Residents.Select(r => r.FirstName));
        Assert.Equal(2, _t.Residents.Items.Count);
    }

    [Fact]
    public async Task Adding_a_resident_needs_exactly_one_of_id_or_new()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(446, GroundTenure.Owned, anna);

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _t.LotService.AddResidentAsync(446, new AddResidentInput(), Ct));

        Assert.Equal("occupancy.add_resident_input", ex.Code);
    }

    [Fact]
    public async Task Ending_and_changing_tenure_go_through_the_lot()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        _t.AddLot(446, GroundTenure.Rented, anna);

        var changed = await _t.LotService.ChangeTenureAsync(446, new(GroundTenure.Owned), Ct);
        Assert.Equal(GroundTenure.Owned, changed.CurrentOccupancy!.GroundTenure);

        var ended = await _t.LotService.EndOccupancyAsync(446, new(new DateOnly(2025, 1, 1)), Ct);
        Assert.Equal(LotStatus.Empty, ended.Status);
        Assert.Null(ended.CurrentOccupancy);
        Assert.Single(ended.History);
    }

    [Fact]
    public async Task Search_by_number_finds_that_lot()
    {
        _t.AddLot(44);
        _t.AddLot(446);

        var result = await _t.LotService.SearchAsync(new LotQuery(Search: "446"), Ct);

        Assert.Equal(446, Assert.Single(result.Items).Number);
    }

    [Fact]
    public async Task Search_by_resident_name_finds_their_current_lot_only()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        var cor = _t.AddResident("Cor", "Bakker");
        var lot12 = _t.AddLot(12, GroundTenure.Owned, anna);
        lot12.StartOccupancy(new DateOnly(2025, 1, 1), GroundTenure.Owned, [cor.Id]); // Anna moved away
        _t.AddLot(446, GroundTenure.Rented, anna);
        _t.AddLot(500);

        var result = await _t.LotService.SearchAsync(new LotQuery(Search: "VRIES"), Ct);

        var item = Assert.Single(result.Items);
        Assert.Equal(446, item.Number);
        Assert.Equal(["Anna de Vries"], item.ResidentNames);
    }

    [Fact]
    public async Task Status_and_tenure_filters()
    {
        var anna = _t.AddResident("Anna", "de Vries");
        var cor = _t.AddResident("Cor", "Bakker");
        _t.AddLot(1, GroundTenure.Owned, anna);
        _t.AddLot(2, GroundTenure.Rented, cor);
        _t.AddLot(3);

        var empty = await _t.LotService.SearchAsync(new LotQuery(Status: LotStatus.Empty), Ct);
        var occupied = await _t.LotService.SearchAsync(new LotQuery(Status: LotStatus.Occupied), Ct);
        var rented = await _t.LotService.SearchAsync(new LotQuery(Tenure: GroundTenure.Rented), Ct);

        Assert.Equal([3], empty.Items.Select(i => i.Number));
        Assert.Equal([1, 2], occupied.Items.Select(i => i.Number));
        Assert.Equal([2], rented.Items.Select(i => i.Number));
    }

    [Fact]
    public async Task List_is_sorted_by_number_and_paged()
    {
        await _t.LotService.CreateRangeAsync(new(1, 120), Ct);

        var page3 = await _t.LotService.SearchAsync(new LotQuery(Page: 3), Ct);

        Assert.Equal(120, page3.TotalCount);
        Assert.Equal(Enumerable.Range(101, 20), page3.Items.Select(i => i.Number));
    }
}
