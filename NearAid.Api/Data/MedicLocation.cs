using NetTopologySuite.Geometries;

namespace NearAid.Api.Data;

/// <summary>
/// A medic's last-known GPS position, recorded when they check in
/// as "available for the current hour".
///
/// Updated from Milestone 1: now linked to a user via UserId
/// so we know WHICH medic is at this location.
/// </summary>
public class MedicLocation
{
    public int    Id     { get; set; }
    public string UserId { get; set; } = string.Empty;

    /// <summary>PostGIS geography point (longitude, latitude) with SRID 4326.</summary>
    public Point Location { get; set; } = null!;

    public DateTime RecordedAt { get; set; }

    // --- Navigation ---
    public ApplicationUser User { get; set; } = null!;
}
