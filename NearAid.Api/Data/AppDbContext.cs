using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;

/// <summary>
/// The main database context for NearAid.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // --- Custom tables ---
    public DbSet<MedicProfile>   MedicProfiles   => Set<MedicProfile>();
    public DbSet<MedicDocument>  MedicDocuments  => Set<MedicDocument>();
    public DbSet<MedicLocation>  MedicLocations  => Set<MedicLocation>();
    public DbSet<DeviceToken>    DeviceTokens    => Set<DeviceToken>();
    public DbSet<AdminAuditLog>  AdminAuditLogs  => Set<AdminAuditLog>();
    public DbSet<EmergencyAlert> EmergencyAlerts => Set<EmergencyAlert>();
    public DbSet<AlertRecipient> AlertRecipients => Set<AlertRecipient>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.HasPostgresExtension("postgis");

        b.Entity<MedicLocation>(e =>
        {
            e.Property(x => x.Location).HasColumnType("geography (point)");
            e.HasIndex(x => x.Location).HasMethod("GIST");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        b.Entity<MedicProfile>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasMany(x => x.Documents).WithOne(x => x.MedicProfile).HasForeignKey(x => x.MedicProfileId);
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.Level).HasConversion<string>();
        });

        b.Entity<DeviceToken>(e =>
        {
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        b.Entity<AdminAuditLog>(e =>
        {
            e.HasOne(x => x.AdminUser).WithMany().HasForeignKey(x => x.AdminUserId);
            e.HasOne(x => x.MedicProfile).WithMany().HasForeignKey(x => x.MedicProfileId);
        });

        b.Entity<EmergencyAlert>(e =>
        {
            e.Property(x => x.Location).HasColumnType("geography (point)");
            e.HasIndex(x => x.Location).HasMethod("GIST");
            e.Property(x => x.Status).HasConversion<string>();
            e.HasOne(x => x.Requester).WithMany().HasForeignKey(x => x.RequesterId);
            e.HasOne(x => x.AcceptedMedic).WithMany().HasForeignKey(x => x.AcceptedMedicId);
        });

        b.Entity<AlertRecipient>(e =>
        {
            e.Property(x => x.Response).HasConversion<string>();
            e.HasIndex(x => new { x.AlertId, x.MedicUserId }).IsUnique();
            e.HasOne(x => x.Alert).WithMany().HasForeignKey(x => x.AlertId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MedicUser).WithMany().HasForeignKey(x => x.MedicUserId);
        });
    }
}
