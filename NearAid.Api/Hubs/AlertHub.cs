using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace NearAid.Api.Hubs;

/// <summary>
/// SignalR hub for the emergency-alert lifecycle (Module C).
///
/// Milestone 1 – hello-world spike: basic connect/group/broadcast.
/// Milestone 2 – authenticated connection (JWT Bearer), user-targeted messages
///               for verification status changes, structured status events.
///
/// The [Authorize] attribute requires a valid JWT token on the WebSocket handshake.
/// The token is passed as ?access_token=... query string (standard SignalR pattern)
/// because WebSockets cannot send Authorization headers.
///
/// Status flow:  Created → Notified → Accepted → EnRoute → Arrived → Closed
///               (or Cancelled / FalseAlarm at any point before Arrived)
/// </summary>
[Authorize]
public class AlertHub : Hub
{
    private readonly ILogger<AlertHub> _logger;

    public AlertHub(ILogger<AlertHub> logger)
    {
        _logger = logger;
    }

    // --- Hello-world spike (M1, kept for backward compat) ---

    /// <summary>
    /// Called by the client right after connecting.
    /// Returns a greeting so we can verify the round-trip.
    /// Now also returns the authenticated user ID.
    /// </summary>
    public async Task Ping(string clientName)
    {
        var userId = Context.UserIdentifier ?? "anonymous";
        await Clients.Caller.SendAsync("Pong",
            $"Hello {clientName}, you are connected as user {userId}!");
    }

    /// <summary>
    /// Requester or medic joins the group for a specific alert
    /// so they receive real-time status updates.
    /// </summary>
    public async Task JoinAlert(string alertId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"alert-{alertId}");
        await Clients.Caller.SendAsync("JoinedAlert", alertId);
        _logger.LogInformation("[AlertHub] User {UserId} joined alert {AlertId}",
            Context.UserIdentifier, alertId);
    }

    /// <summary>
    /// Leave the group (e.g. medic declined, or alert closed).
    /// </summary>
    public async Task LeaveAlert(string alertId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"alert-{alertId}");
        _logger.LogInformation("[AlertHub] User {UserId} left alert {AlertId}",
            Context.UserIdentifier, alertId);
    }

    // --- Alert-lifecycle events (called by the API controllers / IHubContext) ---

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
                UpdatedBy = Context.UserIdentifier,
                Timestamp = DateTime.UtcNow
            });

        _logger.LogInformation("[AlertHub] Alert {AlertId} status → {Status} by {UserId}",
            alertId, status, Context.UserIdentifier);
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("[AlertHub] Client connected: {ConnectionId}, User: {UserId}",
            Context.ConnectionId, Context.UserIdentifier);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("[AlertHub] Client disconnected: {ConnectionId}, User: {UserId}",
            Context.ConnectionId, Context.UserIdentifier);
        await base.OnDisconnectedAsync(exception);
    }
}
