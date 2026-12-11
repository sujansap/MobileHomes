using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Residents;

namespace MobileHomes.Infrastructure.Persistence.Configurations;

internal sealed class LotConfiguration : IEntityTypeConfiguration<Lot>
{
    public void Configure(EntityTypeBuilder<Lot> lot)
    {
        lot.ToTable("Lots");
        lot.HasKey(l => l.Id);
        // Ids are generated in the domain; without this EF treats new owned rows as existing.
        lot.Property(l => l.Id).ValueGeneratedNever();
        lot.HasIndex(l => l.Number).IsUnique();
        lot.Ignore(l => l.CurrentOccupancy);
        lot.Ignore(l => l.IsEmpty);
        lot.Ignore(l => l.HasHistory);

        lot.OwnsMany(l => l.Occupancies, occupancy =>
        {
            occupancy.ToTable("Occupancies");
            occupancy.WithOwner().HasForeignKey("LotId");
            occupancy.HasKey(o => o.Id);
            occupancy.Property(o => o.Id).ValueGeneratedNever();
            occupancy.Property(o => o.GroundTenure).HasConversion<string>().HasMaxLength(20);
            occupancy.Ignore(o => o.IsCurrent);
            occupancy.Ignore(o => o.ResidentIds);

            // The database also guarantees at most one current occupancy per lot.
            occupancy.HasIndex("LotId")
                .IsUnique()
                .HasFilter("\"EndDate\" IS NULL")
                .HasDatabaseName("IX_Occupancies_LotId_Current");

            occupancy.OwnsMany(o => o.Residents, link =>
            {
                link.ToTable("OccupancyResidents");
                link.WithOwner().HasForeignKey("OccupancyId");
                link.HasKey("OccupancyId", nameof(OccupancyResident.ResidentId));
                link.HasOne<Resident>()
                    .WithMany()
                    .HasForeignKey(r => r.ResidentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        });
    }
}
