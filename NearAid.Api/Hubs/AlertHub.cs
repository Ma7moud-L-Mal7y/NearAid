using Microsoft.AspNetCore.SignalR;

namespace NearAid.Api.Hubs;

/// <summary>
/// SignalR hub for the emergency-alert lifecycle (Module C).
/// Milestone 1 – hello-world spike: clients can connect, join a group,
/// and receive a broadcast when an alert's status changes.
///
/// Status flow:  Created → Notified → Accepted → EnRoute → Arrived → Closed
///               (or Cancelled / FalseAlarm at any point before Arrived)
/// </summary>
public class AlertHub : Hub
{
    // --- Hello-world spike (M1) ---

    /// <summary>
    /// Called by the client right after connecting.
    /// Returns a greeting so we can verify the round-trip.
    /// </summary>
    public async Task Ping(string clientName)
    {
        await Clients.Caller.SendAsync("Pong", $"Hello {clientName}, you are connected!");
    }

    /// <summary>
    /// Requester or medic joins the group for a specific alert
    /// so they receive real-time status updates.
    /// </summary>
    public async Task JoinAlert(string alertId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"alert-{alertId}");
        await Clients.Caller.SendAsync("JoinedAlert", alertId);
    }

    /// <summary>
    /// Leave the group (e.g. medic declined, or alert closed).
    /// </summary>
    public async Task LeaveAlert(string alertId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"alert-{alertId}");
    }

    // --- Alert-lifecycle events (called by the API controllers later) ---

    /// <summary>
    /// Broadcasts a status change to everyone in the alert's group.
    /// Status is one of: Notified, Accepted, EnRoute, Arrived, Closed, Cancelled, FalseAlarm.
    /// </summary>
    public async Task UpdateAlertStatus(string alertId, string status, string? medicName = null)
    {
        await Clients.Group($"alert-{alertId}")
            .SendAsync("AlertStatusChanged", new
            {
                AlertId = alertId,
                Status = status,
                MedicName = medicName,
                Timestamp = DateTime.UtcNow
            });
    }

    public override async Task OnConnectedAsync()
    {
        Console.WriteLine($"[AlertHub] Client connected: {Context.ConnectionId}");
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Console.WriteLine($"[AlertHub] Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }
}
