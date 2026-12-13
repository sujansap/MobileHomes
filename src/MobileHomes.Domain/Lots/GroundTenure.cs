namespace MobileHomes.Domain.Lots;

/// <summary>Whether the occupants own the ground under their home or rent it from the park.</summary>
public enum GroundTenure
{
    Owned,
    Rented,

    /// <summary>Not known yet: set by the spreadsheet import, which has no such column.</summary>
    Unknown,
}
