using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;

/// <summary>
/// The main database context for NearAid.
///
/// Inherits from IdentityDbContext instead of plain DbContext.
/// This means EF Core will automatically create all the ASP.NET Core Identity tables
/// (AspNetUsers, AspNetRoles, AspNetUserRoles, etc.) alongside our custom tables.
///
/// Our custom ApplicationUser extends IdentityUser, so the AspNetUsers table
/// gets our extra columns (FullName, CreatedAt) added automatically.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // --- Our custom tables ---
    public DbSet<MedicProfile>  MedicProfiles  => Set<MedicProfile>();
    public DbSet<MedicDocument> MedicDocuments => Set<MedicDocument>();
    public DbSet<MedicLocation> MedicLocations => Set<MedicLocation>();
    public DbSet<DeviceToken>   DeviceTokens   => Set<DeviceToken>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // IMPORTANT: call the base method first — this configures all the
        // Identity tables (users, roles, claims, tokens, etc.)
        base.OnModelCreating(b);

        // Enable PostGIS extension in the database
        b.HasPostgresExtension("postgis");

        // --- MedicLocation: spatial column + index ---
        b.Entity<MedicLocation>(e =>
        {
            e.Property(x => x.Location).HasColumnType("geography (point)");
            e.HasIndex(x => x.Location).HasMethod("GIST");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        // --- MedicProfile: one user has one medic profile ---
        b.Entity<MedicProfile>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasMany(x => x.Documents).WithOne(x => x.MedicProfile).HasForeignKey(x => x.MedicProfileId);
        });

        // --- DeviceToken: a user can have multiple device tokens ---
        b.Entity<DeviceToken>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        // --- AdminAuditLog: links to both the admin user and the medic profile ---
        b.Entity<AdminAuditLog>(e =>
        {
            e.HasOne(x => x.AdminUser).WithMany().HasForeignKey(x => x.AdminUserId);
            e.HasOne(x => x.MedicProfile).WithMany().HasForeignKey(x => x.MedicProfileId);
        });

        // --- Store enums as strings in the database (readable, not magic numbers) ---
        b.Entity<MedicProfile>()
            .Property(x => x.Status)
            .HasConversion<string>();

        b.Entity<MedicProfile>()
            .Property(x => x.Level)
            .HasConversion<string>();
    }
}
