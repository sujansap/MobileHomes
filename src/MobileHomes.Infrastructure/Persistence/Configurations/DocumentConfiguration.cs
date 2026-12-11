using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MobileHomes.Domain.Documents;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Residents;
using MobileHomes.Infrastructure.Identity;

namespace MobileHomes.Infrastructure.Persistence.Configurations;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> document)
    {
        document.ToTable("Documents");
        document.HasKey(d => d.Id);
        document.Property(d => d.Id).ValueGeneratedNever();
        document.Property(d => d.FileName).HasMaxLength(Document.MaxFileNameLength);
        document.Property(d => d.ContentType).HasMaxLength(Document.MaxContentTypeLength);
        document.Property(d => d.StorageKey).HasMaxLength(Document.MaxStorageKeyLength);
        document.Property(d => d.Description).HasMaxLength(Document.MaxDescriptionLength);

        // Restrict: a lot, resident, type or user with documents cannot be deleted from under them.
        document.HasOne<Lot>().WithMany().HasForeignKey(d => d.LotId).OnDelete(DeleteBehavior.Restrict);
        document.HasOne<Resident>().WithMany().HasForeignKey(d => d.ResidentId).OnDelete(DeleteBehavior.Restrict);
        document.HasOne<DocumentType>().WithMany().HasForeignKey(d => d.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
        document.HasOne<AppUser>().WithMany().HasForeignKey(d => d.UploadedByUserId).OnDelete(DeleteBehavior.Restrict);

        document.HasIndex(d => d.StorageKey).IsUnique();
    }
}

internal sealed class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> type)
    {
        type.ToTable("DocumentTypes");
        type.HasKey(t => t.Id);
        type.Property(t => t.Id).ValueGeneratedNever();
        type.Property(t => t.Name).HasMaxLength(DocumentType.MaxNameLength);
        type.Property(t => t.NormalizedName).HasMaxLength(DocumentType.MaxNameLength);
        type.HasIndex(t => t.NormalizedName).IsUnique();
    }
}
