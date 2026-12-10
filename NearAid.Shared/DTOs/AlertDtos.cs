using NearAid.Shared.Enums;

namespace NearAid.Shared.DTOs;

public class CreateAlertRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Notes { get; set; }
}

public class CancelAlertRequest
{
    public bool IsFalseAlarm { get; set; }
    public string? Reason { get; set; }
}

public class MatchedMedicDto
{
    public string MedicUserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public MedicLevel Level { get; set; }
    public double DistanceMeters { get; set; }
    public double PositionAgeMinutes { get; set; }
    public DateTime RecordedAt { get; set; }
}

public class AlertResponse
{
    public int AlertId { get; set; }
    public AlertStatus Status { get; set; }
    public int CurrentRadiusMeters { get; set; }
    public int SearchStep { get; set; }

    /// <summary>
    /// Only populated for the requester, or for the accepted medic after acceptance.
    /// Null before acceptance and null after the event ends (location deleted).
    /// </summary>
    public double? RequesterLat { get; set; }
    public double? RequesterLon { get; set; }

    public string? AcceptedMedicId { get; set; }
    public string? AcceptedMedicName { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    public bool IsLocationDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public List<MatchedMedicDto> MatchedMedics { get; set; } = [];
}

public class UpdateAvailabilityRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsAvailable { get; set; } = true;
}

public class AvailabilityResponse
{
    public bool IsAvailable { get; set; }
    public DateTime? RecordedAt { get; set; }
    public DateTime? AvailableUntilUtc { get; set; }
}
