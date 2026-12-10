using NetTopologySuite.Geometries;

namespace NearAid.Api.Data;

/// <summary>
/// A medic's last-known GPS position, recorded when they check in
/// as "available for the current hour".
/// </summary>
public class MedicLocation
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;

    /// <summary>PostGIS geography point (longitude, latitude) with SRID 4326.</summary>
    public Point Location { get; set; } = null!;

    public bool IsAvailable { get; set; } = true;
    public DateTime RecordedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    // --- Navigation ---
    public ApplicationUser User { get; set; } = null!;
}
