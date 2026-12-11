using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Infrastructure.Persistence.Configurations;

internal sealed class ResidentConfiguration : IEntityTypeConfiguration<Resident>
{
    public void Configure(EntityTypeBuilder<Resident> resident)
    {
        resident.ToTable("Residents");
        resident.HasKey(r => r.Id);
        resident.Property(r => r.Id).ValueGeneratedNever();
        resident.Property(r => r.FirstName).HasMaxLength(Resident.MaxNameLength);
        resident.Property(r => r.LastName).HasMaxLength(Resident.MaxNameLength);
        resident.Property(r => r.Email).HasMaxLength(320);
        resident.Property(r => r.PreferredLanguage).HasMaxLength(50);
        resident.Property(r => r.BillingPreference).HasConversion<string>().HasMaxLength(20);
        resident.Property(r => r.Remarks).HasMaxLength(Resident.MaxRemarksLength);
        resident.Ignore(r => r.FullName);
        resident.HasIndex(r => new { r.LastName, r.FirstName });

        resident.ComplexProperty(r => r.Address, address =>
        {
            address.Property(a => a.Street).HasMaxLength(200);
            address.Property(a => a.HouseNumber).HasMaxLength(20);
            address.Property(a => a.PostalCode).HasMaxLength(20);
            address.Property(a => a.City).HasMaxLength(100);
            address.Property(a => a.Country).HasMaxLength(100);
        });

        // Stored as a jsonb array. EF reads and writes the private list; the property is a read-only view.
        resident.ComplexCollection(r => r.PhoneNumbers, phone =>
        {
            phone.ToJson();
            phone.HasField("_phoneNumbers");
            phone.UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
