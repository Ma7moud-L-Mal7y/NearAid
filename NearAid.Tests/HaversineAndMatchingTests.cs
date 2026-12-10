using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NearAid.Api.Data;
using NearAid.Api.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.Enums;
using NetTopologySuite.Geometries;

namespace NearAid.Tests;

public class HaversineAndMatchingTests
{
    [Fact]
    public void HaversineMeters_ComputesAccurateDistances()
    {
        // Same point -> 0 m
        Assert.Equal(0, GeoMath.HaversineMeters(30.0444, 31.2357, 30.0444, 31.2357), precision: 1);

        // ~230 m apart in Cairo
        var near = GeoMath.HaversineMeters(30.0444, 31.2357, 30.0450, 31.2380);
        Assert.InRange(near, 200, 260);

        // ~10 km apart
        var far = GeoMath.HaversineMeters(30.0444, 31.2357, 30.1000, 31.3000);
        Assert.InRange(far, 8000, 10500);
    }

    [Fact]
    public async Task ExpandingSearch_300m_600m_1km_MatchesExpectedMedics()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var now = DateTime.UtcNow;

        // Emergency at (30.0444, 31.2357)
        // 1 degree lat ≈ 111,320 m -> 0.0018° ≈ 200m, 0.0045° ≈ 500m, 0.0075° ≈ 835m, 0.015° ≈ 1670m
        await SeedApprovedMedicAsync(userManager, db, "m200@test.com", "Medic 200m", 30.0462, 31.2357, now);
        await SeedApprovedMedicAsync(userManager, db, "m500@test.com", "Medic 500m", 30.0489, 31.2357, now);
        await SeedApprovedMedicAsync(userManager, db, "m850@test.com", "Medic 850m", 30.0520, 31.2357, now);
        await SeedApprovedMedicAsync(userManager, db, "m1600@test.com", "Medic 1600m", 30.0594, 31.2357, now);

        var matching = new MedicMatchingService(db);

        var step1 = await matching.FindNearbyMedicsAsync(30.0444, 31.2357, 300, now);
        Assert.Single(step1);
        Assert.Equal("Medic 200m", step1[0].FullName);

        var step2 = await matching.FindNearbyMedicsAsync(30.0444, 31.2357, 600, now);
        Assert.Equal(2, step2.Count);
        Assert.Equal(["Medic 200m", "Medic 500m"], step2.Select(m => m.FullName).ToArray());

        var step3 = await matching.FindNearbyMedicsAsync(30.0444, 31.2357, 1000, now);
        Assert.Equal(3, step3.Count);
        Assert.Equal(["Medic 200m", "Medic 500m", "Medic 850m"], step3.Select(m => m.FullName).ToArray());
    }

    [Fact]
    public async Task StalenessHandling_ExcludesPositionsOlderThanOneHour_Expired_AndUnapproved()
    {
        var (provider, db, _, _) = TestHelpers.CreateTestServices();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var now = DateTime.UtcNow;

        // Fresh (55 min old, expires in 5 min) -> SHOULD match
        await SeedApprovedMedicAsync(userManager, db, "fresh@test.com", "Fresh Medic", 30.0445, 31.2357,
            now.AddMinutes(-55), expiresAt: now.AddMinutes(5));

        // Stale (61 min old) -> MUST be excluded
        await SeedApprovedMedicAsync(userManager, db, "stale@test.com", "Stale Medic", 30.0445, 31.2357,
            now.AddMinutes(-61), expiresAt: now.AddMinutes(5));

        // Expired availability window -> MUST be excluded
        await SeedApprovedMedicAsync(userManager, db, "expired@test.com", "Expired Medic", 30.0445, 31.2357,
            now.AddMinutes(-10), expiresAt: now.AddMinutes(-1));

        // Pending (unapproved) medic -> MUST be excluded
        await SeedApprovedMedicAsync(userManager, db, "pending@test.com", "Pending Medic", 30.0445, 31.2357,
            now.AddMinutes(-5), status: VerificationStatus.Pending);

        var matching = new MedicMatchingService(db);
        var results = await matching.FindNearbyMedicsAsync(30.0444, 31.2357, 1000, now);

        var matched = Assert.Single(results);
        Assert.Equal("Fresh Medic", matched.FullName);
        Assert.InRange(matched.PositionAgeMinutes, 54.9, 55.1);
    }

    private static async Task SeedApprovedMedicAsync(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        string email,
        string name,
        double lat,
        double lon,
        DateTime recordedAt,
        DateTime? expiresAt = null,
        VerificationStatus status = VerificationStatus.Approved)
    {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = name };
        await userManager.CreateAsync(user, "Password1");
        await userManager.AddToRoleAsync(user, AppRoles.Medic);

        db.MedicProfiles.Add(new MedicProfile
        {
            UserId = user.Id,
            Status = status,
            Level = status == VerificationStatus.Approved ? MedicLevel.Doctor : MedicLevel.None
        });

        db.MedicLocations.Add(new MedicLocation
        {
            UserId = user.Id,
            Location = new Point(lon, lat) { SRID = 4326 },
            IsAvailable = true,
            RecordedAt = recordedAt,
            ExpiresAt = expiresAt ?? recordedAt.AddHours(1)
        });

        await db.SaveChangesAsync();
    }
}
