using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Application.Residents;

public sealed record AddressDto(
    string? Street,
    string? HouseNumber,
    string? PostalCode,
    string? City,
    string? Country);

public sealed record PhoneNumberDto(string Number, string? Label);

/// <summary>Input for creating or updating a resident. Only the names are required.</summary>
public sealed record ResidentInput(
    string FirstName,
    string LastName,
    string? Email = null,
    IReadOnlyList<PhoneNumberDto>? PhoneNumbers = null,
    AddressDto? Address = null,
    string? PreferredLanguage = null,
    BillingPreference? BillingPreference = null,
    string? Remarks = null);

public sealed record ResidentListItem(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email,
    string? PhoneNumber,
    string? City);

public sealed record ResidentLotDto(int LotNumber, DateOnly StartDate, DateOnly? EndDate, GroundTenure GroundTenure);

public sealed record ResidentDetail(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email,
    IReadOnlyList<PhoneNumberDto> PhoneNumbers,
    AddressDto Address,
    string? PreferredLanguage,
    BillingPreference? BillingPreference,
    string? Remarks,
    IReadOnlyList<ResidentLotDto> Lots);

public sealed record ResidentSummary(Guid Id, string FirstName, string LastName);
