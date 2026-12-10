using NearAid.Shared.DTOs;

namespace NearAid.Shared.Services;

public sealed class IncomingAlertEvent
{
    public int AlertId { get; set; }
    public string EmergencyType { get; set; } = "Other";
    public double DistanceMeters { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AlertActionResult
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public AlertResponse? Alert { get; init; }

    public static AlertActionResult Ok(AlertResponse alert) => new() { Success = true, Alert = alert };
    public static AlertActionResult Fail(string message, AlertResponse? alert = null) => new() { Success = false, Message = message, Alert = alert };
}
