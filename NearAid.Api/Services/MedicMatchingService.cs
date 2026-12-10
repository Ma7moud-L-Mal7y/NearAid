using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;
using NetTopologySuite.Geometries;

namespace NearAid.Api.Services;

/// <summary>
/// Finds available, approved medics within an expanding search radius (300 m, 600 m, 1 km)
/// while enforcing location-staleness limits (positions older than 1 hour are excluded).
/// </summary>
public class MedicMatchingService
{
    public static readonly int[] SearchRadiusStepsMeters = [300, 600, 1000];
    public static readonly TimeSpan MaxLocationAge = TimeSpan.FromHours(1);

    private readonly AppDbContext _db;

    public MedicMatchingService(AppDbContext db) => _db = db;

    public static int GetRadiusForStep(int step)
    {
        var idx = Math.Clamp(step - 1, 0, SearchRadiusStepsMeters.Length - 1);
        return SearchRadiusStepsMeters[idx];
    }

    public async Task<List<MatchedMedicDto>> FindNearbyMedicsAsync(
        double latitude,
        double longitude,
        int radiusMeters,
        DateTime? nowUtc = null,
        CancellationToken ct = default)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        var stalenessCutoff = now - MaxLocationAge;
        var emergencyPoint = new Point(longitude, latitude) { SRID = 4326 };

        // Base query: only available positions within the 1-hour freshness window and not expired.
        var baseQuery = _db.MedicLocations
            .Include(m => m.User)
            .Where(m => m.IsAvailable && m.RecordedAt >= stalenessCutoff && m.ExpiresAt > now);

        // Use PostGIS spatial index when backed by Npgsql; fall back to full load + Haversine for InMemory tests.
        List<MedicLocation> candidates;
        if (_db.Database.IsNpgsql())
        {
            candidates = await baseQuery
                .Where(m => m.Location.IsWithinDistance(emergencyPoint, radiusMeters))
                .ToListAsync(ct);
        }
        else
        {
            candidates = await baseQuery.ToListAsync(ct);
        }

        if (candidates.Count == 0)
            return [];

        var candidateUserIds = candidates.Select(c => c.UserId).Distinct().ToList();
        var approvedProfiles = await _db.MedicProfiles
            .Where(p => candidateUserIds.Contains(p.UserId) && p.Status == VerificationStatus.Approved)
            .ToDictionaryAsync(p => p.UserId, ct);

        // Keep the latest non-stale location per approved medic, compute Haversine distance & age.
        return candidates
            .Where(c => approvedProfiles.ContainsKey(c.UserId))
            .GroupBy(c => c.UserId)
            .Select(g => g.OrderByDescending(x => x.RecordedAt).First())
            .Select(m =>
            {
                var distance = GeoMath.HaversineMeters(latitude, longitude, m.Location.Y, m.Location.X);
                return new MatchedMedicDto
                {
                    MedicUserId = m.UserId,
                    FullName = m.User.FullName,
                    Level = approvedProfiles[m.UserId].Level,
                    DistanceMeters = Math.Round(distance, 1),
                    PositionAgeMinutes = Math.Round((now - m.RecordedAt).TotalMinutes, 1),
                    RecordedAt = m.RecordedAt
                };
            })
            .Where(m => m.DistanceMeters <= radiusMeters)
            .OrderBy(m => m.DistanceMeters)
            .ToList();
    }
}
