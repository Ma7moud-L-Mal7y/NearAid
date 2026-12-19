using Microsoft.AspNetCore.SignalR.Client;
using NearAid.Shared.Services;

namespace NearAid.Services;

/// <summary>
/// Manages the authenticated SignalR connection to the AlertHub.
/// Student C – Milestone 2: authenticated connection, verification status events.
///
/// Usage:
///   1. After sign-in, call ConnectAsync() with the JWT token.
///   2. Subscribe to events (VerificationStatusChanged, AlertStatusChanged, Pong).
///   3. On sign-out, call DisconnectAsync().
/// </summary>
public interface ISignalRService
{
    /// <summary>Whether the SignalR connection is currently open.</summary>
    bool IsConnected { get; }

    /// <summary>
    /// Connect to the AlertHub with the user's JWT token.
    /// </summary>
    Task ConnectAsync(string jwtToken);

    /// <summary>
    /// Disconnect from the AlertHub (e.g. on sign-out).
    /// </summary>
    Task DisconnectAsync();

    /// <summary>
    /// Fired when the medic's verification status changes (approved/rejected).
    /// </summary>
    event Action<VerificationStatusEvent>? OnVerificationStatusChanged;

    /// <summary>
    /// Fired when an alert's status changes (notified, accepted, en route, etc.).
    /// </summary>
    event Action<AlertStatusEvent>? OnAlertStatusChanged;

    /// <summary>Fired when a nearby emergency alert is dispatched to this medic.</summary>
    event Action<IncomingAlertEvent>? OnIncomingAlert;

    /// <summary>Fired when an incoming alert is accepted by another medic or closed.</summary>
    event Action<int>? OnAlertReleased;

    /// <summary>Fired when a Pong response is received (for connection testing).</summary>
    event Action<string>? OnPong;

    /// <summary>Fired when the connection is lost.</summary>
    event Action<Exception?>? OnDisconnected;

    /// <summary>Fired when the connection is re-established.</summary>
    event Action<string?>? OnReconnected;

    /// <summary>Send a Ping to verify the connection.</summary>
    Task PingAsync(string clientName);

    /// <summary>Join an alert group to receive real-time status updates.</summary>
    Task JoinAlertAsync(string alertId);

    /// <summary>Leave an alert group.</summary>
    Task LeaveAlertAsync(string alertId);

    /// <summary>Broadcast an alert status change to everyone in the alert group.</summary>
    Task UpdateAlertStatusAsync(string alertId, string status, string? medicName = null);
}

/// <summary>Payload received from the VerificationStatusChanged SignalR event.</summary>
public class VerificationStatusEvent
{
    public string Status { get; set; } = string.Empty;
    public string? Level { get; set; }
    public string? Reason { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

/// <summary>Payload received from the AlertStatusChanged SignalR event.</summary>
public class AlertStatusEvent
{
    public string AlertId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? MedicName { get; set; }
    public string? UpdatedBy { get; set; }
    public string? Reason { get; set; }
    public DateTime Timestamp { get; set; }
}
