using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<MedicLocation> MedicLocations => Set<MedicLocation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasPostgresExtension("postgis");
        b.Entity<MedicLocation>().Property(x => x.Location).HasColumnType("geography (point)");
        b.Entity<MedicLocation>().HasIndex(x => x.Location).HasMethod("GIST");
    }
}