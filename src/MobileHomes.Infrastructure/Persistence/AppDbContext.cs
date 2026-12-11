using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MobileHomes.Application.Users;
using AppRoles = MobileHomes.Application.Users.Roles;
using MobileHomes.Domain.Documents;
using MobileHomes.Domain.Lots;
using MobileHomes.Domain.Notes;
using MobileHomes.Domain.Residents;
using MobileHomes.Infrastructure.Identity;

namespace MobileHomes.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Lot> Lots => Set<Lot>();
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<NoteCategory> NoteCategories => Set<NoteCategory>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentType> DocumentTypes => Set<DocumentType>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.Entity<AppUser>().Property(u => u.DisplayName).HasMaxLength(UserService.MaxNameLength);

        // The three fixed roles, with fixed ids so migrations stay stable.
        modelBuilder.Entity<IdentityRole>().HasData(
            Role("0b9c6d5e-6f41-4a59-9d7e-3f5f6c1a0001", AppRoles.Owner),
            Role("0b9c6d5e-6f41-4a59-9d7e-3f5f6c1a0002", AppRoles.Staff),
            Role("0b9c6d5e-6f41-4a59-9d7e-3f5f6c1a0003", AppRoles.Helper));
    }

    private static IdentityRole Role(string id, string name) => new()
    {
        Id = id,
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id,
    };
}
