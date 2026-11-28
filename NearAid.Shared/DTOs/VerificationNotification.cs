namespace NearAid.Shared.DTOs;

/// <summary>
/// SignalR payload sent to a medic when their verification status changes.
/// The client receives this via the "VerificationStatusChanged" event.
/// </summary>
public class VerificationNotification
{
    public string Status { get; set; } = string.Empty;
    public string? Level { get; set; }
    public string? Reason { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
