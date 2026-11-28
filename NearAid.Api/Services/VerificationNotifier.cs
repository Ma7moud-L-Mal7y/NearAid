using Microsoft.AspNetCore.SignalR;
using NearAid.Api.Data;
using NearAid.Api.Hubs;
using NearAid.Shared.Enums;

namespace NearAid.Api.Services;

/// <summary>
/// Sends push notifications and SignalR messages when an admin approves or rejects a medic.
/// Called from the admin MedicsController after updating the verification status.
///
/// Student C – Milestone 2: push on verification decision, delivery of status changes.
/// </summary>
public class VerificationNotifier
{
    private readonly FcmNotificationService _fcm;
    private readonly IHubContext<AlertHub> _hubContext;
    private readonly ILogger<VerificationNotifier> _logger;

    public VerificationNotifier(
        FcmNotificationService fcm,
        IHubContext<AlertHub> hubContext,
        ILogger<VerificationNotifier> logger)
    {
        _fcm = fcm;
        _hubContext = hubContext;
        _logger = logger;
    }

    /// <summary>
    /// Notify the medic of an approval decision via both FCM push and SignalR.
    /// </summary>
    public async Task NotifyApprovedAsync(string medicUserId, MedicLevel level)
    {
        var title = "Application Approved ✅";
        var body = $"Congratulations! You have been approved as a {level}. You can now respond to emergencies.";

        var data = new Dictionary<string, string>
        {
            ["type"] = "verification_decision",
            ["status"] = "Approved",
            ["level"] = level.ToString()
        };

        // 1. FCM push (works even if the app is closed)
        await _fcm.SendToUserAsync(medicUserId, title, body, data);

        // 2. SignalR (instant if the user has an open connection)
        await _hubContext.Clients.User(medicUserId).SendAsync("VerificationStatusChanged", new
        {
            Status = "Approved",
            Level = level.ToString(),
            Message = body,
            Timestamp = DateTime.UtcNow
        });

        _logger.LogInformation("[Notifier] Sent approval notification to user {UserId}, level={Level}", medicUserId, level);
    }

    /// <summary>
    /// Notify the medic of a rejection decision via both FCM push and SignalR.
    /// </summary>
    public async Task NotifyRejectedAsync(string medicUserId, string reason)
    {
        var title = "Application Update";
        var body = $"Your medic application was not approved. Reason: {reason}";

        var data = new Dictionary<string, string>
        {
            ["type"] = "verification_decision",
            ["status"] = "Rejected",
            ["reason"] = reason
        };

        // 1. FCM push
        await _fcm.SendToUserAsync(medicUserId, title, body, data);

        // 2. SignalR
        await _hubContext.Clients.User(medicUserId).SendAsync("VerificationStatusChanged", new
        {
            Status = "Rejected",
            Reason = reason,
            Message = body,
            Timestamp = DateTime.UtcNow
        });

        _logger.LogInformation("[Notifier] Sent rejection notification to user {UserId}", medicUserId);
    }
}
