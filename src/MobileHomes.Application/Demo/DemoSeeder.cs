using MobileHomes.Application.Common;
using MobileHomes.Application.Documents;
using MobileHomes.Application.Users;
using MobileHomes.Domain.Documents;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Application.Demo;

/// <summary>
/// Fills an empty database with invented data for the online demo. Everything goes
/// through the domain rules; dates are relative to today. No real persons: names are
/// random combinations and email addresses use the reserved <c>.example</c> domain.
/// </summary>
public sealed class DemoSeeder(
    ILotRepository lots,
    IResidentRepository residents,
    INoteRepository notes,
    INoteCategoryRepository categories,
    IDocumentRepository documents,
    IDocumentTypeRepository documentTypes,
    IFileStorage storage,
    IIdentityService identity,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public const string OwnerEmail = "eigenaar@demo.example";
    public const string HelperEmail = "hulp@demo.example";
    public const int LotCount = 40;

    /// <summary>The lot with everything on it: partners, earlier owners, notes and documents.</summary>
    public const int ShowcaseLot = 7;

    private static readonly string[] FirstNames =
        ["Anna", "Bram", "Carla", "Dirk", "Els", "Frank", "Greet", "Hans", "Ingrid", "Jan", "Karin", "Luc", "Marie", "Nico", "Olga", "Paul", "Rita"];

    private static readonly string[] LastNames =
        ["Vermeulen", "de Boer", "Claes", "Janssen", "Wouters", "Smit", "Martens", "Visser", "Jacobs", "Mulder", "Goossens", "Bakker", "Lemmens"];

    private static readonly (string PostalCode, string City, string Country)[] Cities =
        [("2000", "Antwerpen", "België"), ("5611 AA", "Eindhoven", "Nederland"), ("9000", "Gent", "België"), ("50667", "Köln", "Duitsland")];

    private int _people;

    public async Task SeedAsync(string password, CancellationToken ct)
    {
        var owner = await identity.CreateAsync(OwnerEmail, "Demo Eigenaar", Roles.Owner, password, mustChangePassword: false, ct);
        var helper = await identity.CreateAsync(HelperEmail, "Demo Hulp", Roles.Helper, password, mustChangePassword: false, ct);

        var byNumber = SeedLots();
        SeedNotes(byNumber, owner.Id, helper.Id);
        await SeedDocumentsAsync(byNumber, owner.Id, ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private Dictionary<int, Lot> SeedLots()
    {
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var result = new Dictionary<int, Lot>();
        for (var number = 1; number <= LotCount; number++)
        {
            var lot = new Lot(number);
            if (number == ShowcaseLot)
            {
                lot.StartOccupancy(today.AddYears(-19), GroundTenure.Rented, [NewResident().Id]);
                lot.StartOccupancy(today.AddYears(-11), GroundTenure.Rented, [NewResident().Id, NewResident().Id]);
            }

            if (number % 8 != 0) // every eighth lot is empty
            {
                var people = number % 5 == 0 || number == ShowcaseLot ? 2 : 1;
                var tenure = number % 9 == 0 ? GroundTenure.Unknown : number % 3 == 0 ? GroundTenure.Owned : GroundTenure.Rented;
                lot.StartOccupancy(
                    today.AddDays(-200 - number * 67),
                    tenure,
                    Enumerable.Range(0, people).Select(_ => NewResident().Id).ToList());
            }

            lots.Add(lot);
            result[number] = lot;
        }

        return result;
    }

    private Resident NewResident()
    {
        var i = _people++;
        var first = FirstNames[i % FirstNames.Length];
        var last = LastNames[i % LastNames.Length];
        var resident = new Resident(first, last);
        resident.ChangeEmail(i % 6 == 5 ? null : $"{first}.{last.Replace(" ", "")}{i + 1}@post.example".ToLowerInvariant());
        resident.ReplacePhoneNumbers(i % 4 == 0
            ? [new PhoneNumber($"+32 470 00 00 {i:D2}", "mobiel"), new PhoneNumber($"+32 3 000 00 {i:D2}", "thuis")]
            : [new PhoneNumber($"+32 470 00 00 {i:D2}", "mobiel")]);
        var (postalCode, city, country) = Cities[i % Cities.Length];
        resident.ChangeAddress(new Address("Voorbeeldstraat", (i + 1).ToString(), postalCode, city, country));
        resident.ChangePreferences(
            country == "Duitsland" ? "Duits" : "Nederlands",
            i % 3 == 0 ? BillingPreference.Post : BillingPreference.Online);
        resident.ChangeRemarks(i % 10 == 3 ? "Liefst bellen na 17 uur." : null);
        residents.Add(resident);
        return resident;
    }

    private void SeedNotes(Dictionary<int, Lot> byNumber, string owner, string helper)
    {
        NoteCategory Category(string name)
        {
            var category = new NoteCategory(name);
            categories.Add(category);
            return category;
        }

        var complaint = Category("Klacht");
        var repair = Category("Herstelling");
        var invoice = Category("Vraag factuur");
        var info = Category("Informatie");

        Note Add(int daysAgo, NoteCategory category, NoteStatus? status, string author, int? lot, string text)
        {
            var at = clock.UtcNow.AddDays(-daysAgo);
            var residentId = lot is { } n ? byNumber[n].CurrentOccupancy?.ResidentIds.First() : null;
            var note = Note.Create(
                new NoteContent(at, lot is { } number ? byNumber[number].Id : null, residentId, category.Id, text), status, author, at);
            notes.Add(note);
            return note;
        }

        Add(1, complaint, NoteStatus.Open, helper, 12, "Straatlamp voor de standplaats knippert de hele nacht.");
        Add(2, invoice, NoteStatus.Open, owner, 3, "Begrijpt de afrekening van het waterverbruik niet. Vraagt om uitleg.");

        Add(6, repair, NoteStatus.Open, helper, ShowcaseLot, "Waterleiding lekt bij de aansluiting aan de achterkant.")
            .AddFollowUp("Loodgieter gebeld, komt deze week langs.", NoteStatus.InProgress, owner, clock.UtcNow.AddDays(-5));

        var noise = Add(24, complaint, NoteStatus.Open, owner, 18, "Geluidsoverlast van de buren na 23 uur.");
        noise.AddFollowUp("Met beide bewoners gesproken.", NoteStatus.InProgress, owner, clock.UtcNow.AddDays(-22));
        noise.AddFollowUp("Geen klachten meer, afgesloten.", NoteStatus.Resolved, helper, clock.UtcNow.AddDays(-10));

        Add(40, repair, NoteStatus.Open, helper, 25, "Slagboom opent niet met de badge.")
            .AddFollowUp("Nieuwe badge gegeven.", NoteStatus.Resolved, helper, clock.UtcNow.AddDays(-39));

        Add(9, info, null, owner, ShowcaseLot, "Is de komende twee weken met vakantie. Dochter heeft een sleutel.");
        Add(14, info, null, owner, null, "Glascontainer wordt voortaan op dinsdag geleegd.");
        Add(60, info, null, helper, null, "Speeltuin gecontroleerd, alles in orde.");
        Add(75, info, null, helper, 2, "Pakketje aangenomen aan het onthaal.")
            .Void("Bij de verkeerde standplaats genoteerd.", owner, clock.UtcNow.AddDays(-74));
    }

    private async Task SeedDocumentsAsync(Dictionary<int, Lot> byNumber, string owner, CancellationToken ct)
    {
        DocumentType Type(string name, bool confidential = false)
        {
            var type = new DocumentType(name);
            type.SetConfidential(confidential);
            documentTypes.Add(type);
            return type;
        }

        var contract = Type("Contract");
        var letter = Type("Brief");
        var idCopy = Type("ID-kopie", confidential: true);

        async Task Add(int lotNumber, Occupancy occupancy, DocumentType type, string fileName, string description)
        {
            var bytes = DemoPdf.Create(
                $"{type.Name} - standplaats {lotNumber}",
                "Dit is een voorbeelddocument uit de demo.",
                "Alle namen en gegevens zijn verzonnen.");
            var key = Guid.CreateVersion7().ToString("N");
            using var content = new MemoryStream(bytes);
            await storage.SaveAsync(key, content, ct);
            documents.Add(Document.Create(
                new DocumentDetails(byNumber[lotNumber].Id, occupancy.ResidentIds.First(), type.Id, occupancy.StartDate, description),
                new StoredFile(fileName, FileTypes.Pdf, bytes.Length, key),
                owner,
                clock.UtcNow));
        }

        var showcase = byNumber[ShowcaseLot];
        var current = showcase.CurrentOccupancy!;
        await Add(ShowcaseLot, showcase.Occupancies.First(), contract, "contract-vorige-eigenaar.pdf", "Contract van een vorige eigenaar");
        await Add(ShowcaseLot, current, contract, "contract.pdf", "Getekend contract");
        await Add(ShowcaseLot, current, letter, "welkomstbrief.pdf", "Welkomstbrief met parkreglement");
        await Add(ShowcaseLot, current, idCopy, "id-kopie.pdf", "Niet zichtbaar voor de hulp");
        await Add(12, byNumber[12].CurrentOccupancy!, contract, "contract.pdf", "Getekend contract");
    }
}
