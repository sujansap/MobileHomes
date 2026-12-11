using System.Net.Mail;
using MobileHomes.Domain.Common;

namespace MobileHomes.Domain.Residents;

/// <summary>A person living on (or who lived on) a lot. Only the name is required.</summary>
public sealed class Resident
{
    public const int MaxNameLength = 200;
    public const int MaxRemarksLength = 4000;

    private readonly List<PhoneNumber> _phoneNumbers = [];

    private Resident() { }

    public Resident(string firstName, string lastName)
    {
        Id = Guid.CreateVersion7();
        Rename(firstName, lastName);
    }

    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = "";
    public string LastName { get; private set; } = "";
    public string? Email { get; private set; }
    public Address Address { get; private set; } = Address.Empty;
    public string? PreferredLanguage { get; private set; }
    public BillingPreference? BillingPreference { get; private set; }
    public string? Remarks { get; private set; }
    /// <summary>Read-only view; use <see cref="ReplacePhoneNumbers"/> to change.</summary>
    public IList<PhoneNumber> PhoneNumbers => _phoneNumbers.AsReadOnly();
    public string FullName => $"{FirstName} {LastName}";

    public void Rename(string firstName, string lastName)
    {
        FirstName = RequireName(firstName, "resident.first_name_required");
        LastName = RequireName(lastName, "resident.last_name_required");
    }

    public void ChangeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            Email = null;
            return;
        }

        email = email.Trim();
        if (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
        {
            throw new DomainException("resident.email_invalid", "The email address is not valid.");
        }

        Email = email;
    }

    public void ReplacePhoneNumbers(IEnumerable<PhoneNumber> phoneNumbers)
    {
        _phoneNumbers.Clear();
        _phoneNumbers.AddRange(phoneNumbers);
    }

    public void ChangeAddress(Address address) => Address = address.Normalized();

    public void ChangePreferences(string? preferredLanguage, BillingPreference? billingPreference)
    {
        PreferredLanguage = string.IsNullOrWhiteSpace(preferredLanguage) ? null : preferredLanguage.Trim();
        BillingPreference = billingPreference;
    }

    public void ChangeRemarks(string? remarks)
    {
        if (remarks is { Length: > MaxRemarksLength })
        {
            throw new DomainException(
                "resident.remarks_too_long", $"Remarks can be at most {MaxRemarksLength} characters.");
        }

        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
    }

    private static string RequireName(string? value, string code)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(code, "A name is required.");
        }

        value = value.Trim();
        if (value.Length > MaxNameLength)
        {
            throw new DomainException("resident.name_too_long", $"A name can be at most {MaxNameLength} characters.");
        }

        return value;
    }
}
