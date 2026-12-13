using System.Text;
using Microsoft.Extensions.Configuration;
using MobileHomes.Api.Demo;
using MobileHomes.Application.Demo;
using MobileHomes.Application.Documents;
using MobileHomes.Application.Users;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
using MobileHomes.Infrastructure.Demo;
using MobileHomes.Tests.Fakes;

namespace MobileHomes.Tests.Application;

public class DemoTests
{
    private const string Password = "demo demo demo";
    private static readonly string DemoFiles = Path.Combine("/tmp", DemoReset.FilesFolderName);

    [Theory]
    [InlineData("mobilehomes")]
    [InlineData("demo")]
    [InlineData("mobilehomes_demo2")]
    [InlineData("mobilehomes_DEMO")]
    public void Reset_refuses_a_database_that_is_not_a_demo(string database) =>
        Assert.Throws<InvalidOperationException>(() =>
            DemoReset.EnsureDemoTargets($"Host=localhost;Database={database}", DemoFiles));

    [Fact]
    public void Reset_refuses_a_missing_database_name_and_another_folder()
    {
        Assert.Throws<InvalidOperationException>(() => DemoReset.EnsureDemoTargets("Host=localhost;Username=x_demo", DemoFiles));
        Assert.Throws<InvalidOperationException>(() =>
            DemoReset.EnsureDemoTargets("Host=localhost;Database=mobilehomes_demo", "/srv/App_Data/files"));

        DemoReset.EnsureDemoTargets("Host=localhost;Database=mobilehomes_demo", DemoFiles); // does not throw
        DemoReset.EnsureDemoTargets("Host=localhost;Database=mobilehomes_demo", DemoSettings.FilesPath);
    }

    [Fact]
    public void Demo_is_off_by_default_and_needs_a_password()
    {
        static DemoSettings From(params (string Key, string Value)[] values) => DemoSettings.From(
            new ConfigurationBuilder().AddInMemoryCollection(values.Select(v => KeyValuePair.Create(v.Key, (string?)v.Value))).Build());

        Assert.False(From().Enabled);
        Assert.Throws<InvalidOperationException>(() => From(("Demo:Enabled", "true"), ("Demo:Password", "kort")));
        Assert.True(From(("Demo:Enabled", "true"), ("Demo:Password", Password)).Enabled);
    }

    [Fact]
    public async Task Seed_shows_every_part_of_the_app()
    {
        var t = new TestHarness();

        await t.DemoSeeder.SeedAsync(Password, CancellationToken.None);

        Assert.Equal([Roles.Owner, Roles.Helper], t.Identity.Users.Select(u => u.Role));
        Assert.All(t.Identity.Users, u => Assert.False(u.MustChangePassword));
        Assert.Equal(DemoSeeder.LotCount, t.Lots.Items.Count);
        Assert.Contains(t.Lots.Items, l => l.IsEmpty);
        Assert.Equal(
            Enum.GetValues<GroundTenure>(),
            t.Lots.Items.Where(l => !l.IsEmpty).Select(l => l.CurrentOccupancy!.GroundTenure).Distinct().Order());
        Assert.Equal(3, t.Lots.Items.Single(l => l.Number == DemoSeeder.ShowcaseLot).Occupancies.Count);
        Assert.Equal(
            [null, NoteStatus.Open, NoteStatus.InProgress, NoteStatus.Resolved],
            t.Notes.Items.Select(n => n.Status).Distinct().Order());
        Assert.All(t.Residents.Items, r => Assert.True(r.Email is null || r.Email.EndsWith(".example", StringComparison.Ordinal)));
        Assert.All(t.Documents.Items, d => Assert.Equal(d.SizeBytes, t.Storage.Files[d.StorageKey].Length));
        Assert.Contains(t.DocumentTypes.Items, d => d.IsConfidential);
    }

    [Fact]
    public async Task Demo_documents_are_valid_pdfs()
    {
        var t = new TestHarness();
        await t.DemoSeeder.SeedAsync(Password, CancellationToken.None);

        Assert.All(t.Storage.Files.Values, bytes =>
        {
            Assert.Equal(FileTypes.Pdf, FileTypes.Detect(bytes));
            var text = Encoding.ASCII.GetString(bytes);
            var xref = int.Parse(text.Split("startxref\n")[1].Split('\n')[0]);
            Assert.Equal("xref", text.Substring(xref, 4));
        });
    }
}
