using MobileHomes.Domain.Common;

namespace MobileHomes.Domain.Residents;

/// <summary>A phone number with an optional label such as "mobiel" or "partner".</summary>
public sealed class PhoneNumber
{
    private PhoneNumber() { }

    public PhoneNumber(string number, string? label = null)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            throw new DomainException("resident.phone_required", "A phone number cannot be empty.");
        }

        Number = number.Trim();
        Label = string.IsNullOrWhiteSpace(label) ? null : label.Trim();
    }

    public string Number { get; private set; } = "";
    public string? Label { get; private set; }
}
