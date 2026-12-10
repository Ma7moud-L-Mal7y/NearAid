namespace NearAid.Shared.DTOs;

/// <summary>
/// Lightweight alert info for medic incoming-alert UI (mock/client-side until backend adds endpoint).
/// </summary>
public class IncomingAlertDto
{
    public int AlertId { get; set; }
    public string Status { get; set; } = string.Empty;
    public double DistanceMeters { get; set; }
    public int RadiusMeters { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? Notes { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}
