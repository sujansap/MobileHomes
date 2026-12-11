using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
using MobileHomes.Domain.Residents;
using MobileHomes.Infrastructure.Identity;

namespace MobileHomes.Infrastructure.Persistence.Configurations;

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> note)
    {
        note.ToTable("Notes");
        note.HasKey(n => n.Id);
        note.Property(n => n.Id).ValueGeneratedNever();
        note.Property(n => n.Text).HasMaxLength(Note.MaxTextLength);
        note.Property(n => n.Status).HasConversion<string>().HasMaxLength(20);
        note.Property(n => n.VoidReason).HasMaxLength(Note.MaxVoidReasonLength);
        note.Ignore(n => n.IsVoid);

        // Restrict everywhere: notes are never deleted, so nothing they point to may be.
        note.HasOne<Lot>().WithMany().HasForeignKey(n => n.LotId).OnDelete(DeleteBehavior.Restrict);
        note.HasOne<Resident>().WithMany().HasForeignKey(n => n.ResidentId).OnDelete(DeleteBehavior.Restrict);
        note.HasOne<NoteCategory>().WithMany().HasForeignKey(n => n.CategoryId).OnDelete(DeleteBehavior.Restrict);
        note.HasOne<AppUser>().WithMany().HasForeignKey(n => n.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        note.HasOne<AppUser>().WithMany().HasForeignKey(n => n.EditedByUserId).OnDelete(DeleteBehavior.Restrict);
        note.HasOne<AppUser>().WithMany().HasForeignKey(n => n.VoidedByUserId).OnDelete(DeleteBehavior.Restrict);

        note.HasIndex(n => n.OccurredAt);
        note.HasIndex(n => n.Status);

        note.OwnsMany(n => n.FollowUps, followUp =>
        {
            followUp.ToTable("NoteFollowUps");
            followUp.WithOwner().HasForeignKey("NoteId");
            followUp.HasKey(f => f.Id);
            followUp.Property(f => f.Id).ValueGeneratedNever();
            followUp.Property(f => f.Text).HasMaxLength(Note.MaxTextLength);
            followUp.Property(f => f.OldStatus).HasConversion<string>().HasMaxLength(20);
            followUp.Property(f => f.NewStatus).HasConversion<string>().HasMaxLength(20);
            followUp.HasOne<AppUser>().WithMany().HasForeignKey(f => f.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

internal sealed class NoteCategoryConfiguration : IEntityTypeConfiguration<NoteCategory>
{
    public void Configure(EntityTypeBuilder<NoteCategory> category)
    {
        category.ToTable("NoteCategories");
        category.HasKey(c => c.Id);
        category.Property(c => c.Id).ValueGeneratedNever();
        category.Property(c => c.Name).HasMaxLength(NoteCategory.MaxNameLength);
        category.Property(c => c.NormalizedName).HasMaxLength(NoteCategory.MaxNameLength);
        category.HasIndex(c => c.NormalizedName).IsUnique();
    }
}
