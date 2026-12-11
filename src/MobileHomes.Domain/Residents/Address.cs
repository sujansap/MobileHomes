namespace MobileHomes.Domain.Residents;

/// <summary>Postal address. Every part is optional because imported data can be incomplete.</summary>
public sealed record Address(
    string? Street,
    string? HouseNumber,
    string? PostalCode,
    string? City,
    string? Country)
{
    public static Address Empty { get; } = new(null, null, null, null, null);

    /// <summary>Returns a copy with blank parts turned into null and the rest trimmed.</summary>
    public Address Normalized() => new(
        Clean(Street), Clean(HouseNumber), Clean(PostalCode), Clean(City), Clean(Country));

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
