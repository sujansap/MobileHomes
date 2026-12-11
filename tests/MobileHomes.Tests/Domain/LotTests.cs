using MobileHomes.Domain.Common;
using MobileHomes.Domain.Lots;

namespace MobileHomes.Tests.Domain;

public class LotTests
{
    private static readonly DateOnly Jan1 = new(2024, 1, 1);
    private static readonly Guid Anna = Guid.NewGuid();
    private static readonly Guid Ben = Guid.NewGuid();
    private static readonly Guid Cor = Guid.NewGuid();

    private static string CodeOf(Action act) => Assert.Throws<DomainException>(act).Code;

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Number_must_be_positive(int number) =>
        Assert.Equal("lot.number_invalid", CodeOf(() => new Lot(number)));

    [Fact]
    public void New_lot_is_empty()
    {
        var lot = new Lot(446);

        Assert.True(lot.IsEmpty);
        Assert.False(lot.HasHistory);
    }

    [Fact]
    public void Starting_an_occupancy_on_an_empty_lot_makes_it_occupied()
    {
        var lot = new Lot(446);

        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna, Ben]);

        Assert.False(lot.IsEmpty);
        Assert.Equal(GroundTenure.Rented, lot.CurrentOccupancy!.GroundTenure);
        Assert.Equal([Anna, Ben], lot.CurrentOccupancy.ResidentIds);
    }

    [Fact]
    public void New_occupancy_ends_the_current_one_on_the_new_start_date()
    {
        var lot = new Lot(446);
        var first = lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);
        var newStart = new DateOnly(2025, 6, 1);

        var second = lot.StartOccupancy(newStart, GroundTenure.Owned, [Cor]);

        Assert.Equal(newStart, first.EndDate);
        Assert.False(first.IsCurrent);
        Assert.Same(second, lot.CurrentOccupancy);
        Assert.Equal(2, lot.Occupancies.Count);
        Assert.Equal([Anna], first.ResidentIds); // history is kept unchanged
    }

    [Fact]
    public void Start_date_before_current_start_is_rejected()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);

        Assert.Equal(
            "occupancy.start_before_current",
            CodeOf(() => lot.StartOccupancy(Jan1.AddDays(-1), GroundTenure.Owned, [Ben])));
        Assert.Null(lot.CurrentOccupancy!.EndDate);
    }

    [Fact]
    public void Start_date_before_previous_end_is_rejected_on_an_empty_lot()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);
        lot.EndOccupancy(new DateOnly(2024, 6, 1));

        Assert.Equal(
            "occupancy.start_before_previous_end",
            CodeOf(() => lot.StartOccupancy(new DateOnly(2024, 5, 1), GroundTenure.Owned, [Ben])));
    }

    [Fact]
    public void Occupancy_without_residents_is_rejected()
    {
        var lot = new Lot(446);

        Assert.Equal("occupancy.no_residents", CodeOf(() => lot.StartOccupancy(Jan1, GroundTenure.Owned, [])));
        Assert.True(lot.IsEmpty);
    }

    [Fact]
    public void Same_resident_twice_in_new_occupancy_is_rejected()
    {
        var lot = new Lot(446);

        Assert.Equal(
            "occupancy.duplicate_resident",
            CodeOf(() => lot.StartOccupancy(Jan1, GroundTenure.Owned, [Anna, Anna])));
    }

    [Fact]
    public void Ending_the_occupancy_empties_the_lot()
    {
        var lot = new Lot(446);
        var occupancy = lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);

        lot.EndOccupancy(new DateOnly(2024, 12, 31));

        Assert.True(lot.IsEmpty);
        Assert.True(lot.HasHistory);
        Assert.Equal(new DateOnly(2024, 12, 31), occupancy.EndDate);
    }

    [Fact]
    public void End_date_before_start_is_rejected()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);

        Assert.Equal("occupancy.end_before_start", CodeOf(() => lot.EndOccupancy(Jan1.AddDays(-1))));
    }

    [Fact]
    public void Changes_to_an_empty_lot_are_rejected()
    {
        var lot = new Lot(446);

        Assert.Equal("lot.empty", CodeOf(() => lot.EndOccupancy(Jan1)));
        Assert.Equal("lot.empty", CodeOf(() => lot.ChangeTenure(GroundTenure.Owned)));
        Assert.Equal("lot.empty", CodeOf(() => lot.AddResident(Anna)));
        Assert.Equal("lot.empty", CodeOf(() => lot.RemoveResident(Anna)));
    }

    [Fact]
    public void Changes_after_ending_do_not_touch_past_occupancies()
    {
        var lot = new Lot(446);
        var past = lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);
        lot.StartOccupancy(new DateOnly(2025, 1, 1), GroundTenure.Rented, [Ben]);

        lot.ChangeTenure(GroundTenure.Owned);
        lot.AddResident(Cor);

        Assert.Equal(GroundTenure.Rented, past.GroundTenure);
        Assert.Equal([Anna], past.ResidentIds);
    }

    [Fact]
    public void Tenure_can_change_on_the_current_occupancy()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);

        lot.ChangeTenure(GroundTenure.Owned);

        Assert.Equal(GroundTenure.Owned, lot.CurrentOccupancy!.GroundTenure);
    }

    [Fact]
    public void Partner_can_be_added_and_removed()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);

        lot.AddResident(Ben);
        Assert.Equal([Anna, Ben], lot.CurrentOccupancy!.ResidentIds);

        lot.RemoveResident(Anna);
        Assert.Equal([Ben], lot.CurrentOccupancy.ResidentIds);
    }

    [Fact]
    public void Adding_a_resident_twice_is_rejected()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);

        Assert.Equal("occupancy.duplicate_resident", CodeOf(() => lot.AddResident(Anna)));
    }

    [Fact]
    public void Removing_the_last_resident_is_rejected()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna]);

        Assert.Equal("occupancy.last_resident", CodeOf(() => lot.RemoveResident(Anna)));
    }

    [Fact]
    public void Removing_an_unknown_resident_is_rejected()
    {
        var lot = new Lot(446);
        lot.StartOccupancy(Jan1, GroundTenure.Rented, [Anna, Ben]);

        Assert.Equal("occupancy.resident_not_found", CodeOf(() => lot.RemoveResident(Cor)));
    }
}
