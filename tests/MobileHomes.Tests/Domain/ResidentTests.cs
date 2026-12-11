using MobileHomes.Domain.Common;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Tests.Domain;

public class ResidentTests
{
    private static string CodeOf(Action act) => Assert.Throws<DomainException>(act).Code;

    [Fact]
    public void Names_are_trimmed()
    {
        var resident = new Resident("  Jan ", " Jansen  ");

        Assert.Equal("Jan", resident.FirstName);
        Assert.Equal("Jansen", resident.LastName);
    }

    [Theory]
    [InlineData("", "Jansen", "resident.first_name_required")]
    [InlineData("Jan", "   ", "resident.last_name_required")]
    public void Names_are_required(string first, string last, string code) =>
        Assert.Equal(code, CodeOf(() => new Resident(first, last)));

    [Fact]
    public void Name_longer_than_limit_is_rejected() =>
        Assert.Equal(
            "resident.name_too_long",
            CodeOf(() => new Resident(new string('a', Resident.MaxNameLength + 1), "Jansen")));

    [Theory]
    [InlineData("geen-email")]
    [InlineData("jan@")]
    [InlineData("Jan <jan@example.nl>")]
    public void Invalid_email_is_rejected(string email)
    {
        var resident = new Resident("Jan", "Jansen");

        Assert.Equal("resident.email_invalid", CodeOf(() => resident.ChangeEmail(email)));
    }

    [Fact]
    public void Blank_email_clears_it()
    {
        var resident = new Resident("Jan", "Jansen");
        resident.ChangeEmail("jan@example.nl");

        resident.ChangeEmail("  ");

        Assert.Null(resident.Email);
    }

    [Fact]
    public void Remarks_longer_than_limit_are_rejected()
    {
        var resident = new Resident("Jan", "Jansen");

        Assert.Equal(
            "resident.remarks_too_long",
            CodeOf(() => resident.ChangeRemarks(new string('x', Resident.MaxRemarksLength + 1))));
    }

    [Fact]
    public void Address_blank_parts_become_null()
    {
        var resident = new Resident("Jan", "Jansen");

        resident.ChangeAddress(new Address(" Dorpsstraat ", "", "1234 AB", null, " Nederland"));

        Assert.Equal(new Address("Dorpsstraat", null, "1234 AB", null, "Nederland"), resident.Address);
    }

    [Fact]
    public void Phone_numbers_are_replaced_and_read_only()
    {
        var resident = new Resident("Jan", "Jansen");
        resident.ReplacePhoneNumbers([new PhoneNumber("0612345678", "mobiel")]);

        resident.ReplacePhoneNumbers([new PhoneNumber("0201234567"), new PhoneNumber("0687654321", "partner")]);

        Assert.Equal(["0201234567", "0687654321"], resident.PhoneNumbers.Select(p => p.Number));
        Assert.Throws<NotSupportedException>(() => resident.PhoneNumbers.Add(new PhoneNumber("1")));
    }

    [Fact]
    public void Empty_phone_number_is_rejected() =>
        Assert.Equal("resident.phone_required", CodeOf(() => new PhoneNumber(" ")));
}
