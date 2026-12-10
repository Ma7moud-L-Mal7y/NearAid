using NearAid.Shared.Enums;
using NetTopologySuite.Geometries;

namespace NearAid.Api.Data;

/// <summary>
/// Represents an emergency alert created by a requester.
/// Location is nullable so it can be deleted once the event ends (Closed / Cancelled / FalseAlarm).
/// </summary>
public class EmergencyAlert
{
    public int Id { get; set; }
    public string RequesterId { get; set; } = string.Empty;

    /// <summary>Incident GPS point (SRID 4326). Set to null when the event ends.</summary>
    public Point? Location { get; set; }

    public AlertStatus Status { get; set; } = AlertStatus.Searching;

    /// <summary>Expanding search step: 1 = 300 m, 2 = 600 m, 3 = 1000 m.</summary>
    public int SearchStep { get; set; } = 1;
    public int CurrentRadiusMeters { get; set; } = 300;

    public string? AcceptedMedicId { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastExpandedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime? LocationDeletedAt { get; set; }

    // --- Navigation ---
    public ApplicationUser Requester { get; set; } = null!;
    public ApplicationUser? AcceptedMedic { get; set; }
}
