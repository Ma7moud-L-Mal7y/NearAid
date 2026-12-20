using Microsoft.AspNetCore.SignalR;
using NearAid.Api.Data;
using NearAid.Api.Hubs;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Api.Services;

/// <summary>
/// Student C – Milestone 3: real-time SignalR + high-priority FCM alert dispatch,
/// status-change broadcasts, and release of other medics on first-accept-wins.
/// </summary>
public class AlertNotifier
{
    private readonly FcmNotificationService _fcm;
    private readonly IHubContext<AlertHub> _hub;
    private readonly ILogger<AlertNotifier> _logger;

    public AlertNotifier(FcmNotificationService fcm, IHubContext<AlertHub> hub, ILogger<AlertNotifier> logger)
    {
        _fcm = fcm;
        _hub = hub;
        _logger = logger;
    }

    /// <summary>
    /// Notifies newly matched medics of an incoming emergency alert via SignalR and high-priority FCM.
    /// Never includes exact requester coordinates before acceptance.
    /// </summary>
    public async Task NotifyIncomingMedicsAsync(
        EmergencyAlert alert,
        IEnumerable<MatchedMedicDto> newMatches,
        CancellationToken ct = default)
    {
        var emergencyType = string.IsNullOrWhiteSpace(alert.Notes) ? "Emergency" : alert.Notes;

        foreach (var medic in newMatches)
        {
            await _hub.Clients.User(medic.MedicUserId)
                .SendAsync("IncomingAlert", new
                {
                    AlertId = alert.Id,
                    EmergencyType = emergencyType,
                    DistanceMeters = medic.DistanceMeters,
                    RadiusMeters = alert.CurrentRadiusMeters,
                    CreatedAt = alert.CreatedAt,
                    Notes = alert.Notes
                }, ct);

            await _fcm.SendToUserAsync(
                medic.MedicUserId,
                "Emergency Alert Nearby",
                $"{emergencyType} • ~{Math.Max(50, (int)Math.Round(medic.DistanceMeters))} m away",
                new Dictionary<string, string>
                {
                    ["type"] = "emergency_alert",
                    ["alertId"] = alert.Id.ToString(),
                    ["emergencyType"] = emergencyType,
                    ["distanceMeters"] = Math.Round(medic.DistanceMeters, 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["radiusMeters"] = alert.CurrentRadiusMeters.ToString(),
                    ["createdAt"] = alert.CreatedAt.ToString("O"),
                    ["notes"] = alert.Notes ?? string.Empty,
                    ["actionAcceptUrl"] = $"/api/alerts/{alert.Id}/accept",
                    ["actionDeclineUrl"] = $"/api/alerts/{alert.Id}/decline"
                },
                highPriority: true);

            _logger.LogInformation(
                "[AlertNotifier] Dispatched IncomingAlert for Alert {AlertId} to Medic {MedicUserId} ({Distance} m)",
                alert.Id, medic.MedicUserId, medic.DistanceMeters);
        }
    }

    /// <summary>
    /// Releases other notified medics once an alert is accepted or closed/cancelled.
    /// </summary>
    public async Task ReleaseOtherMedicsAsync(
        int alertId,
        IEnumerable<string> releasedMedicIds,
        string reason,
        CancellationToken ct = default)
    {
        foreach (var medicId in releasedMedicIds)
        {
            await _hub.Clients.User(medicId)
                .SendAsync("AlertReleased", new
                {
                    AlertId = alertId,
                    Reason = reason,
                    Timestamp = DateTime.UtcNow
                }, ct);

            await _fcm.SendToUserAsync(
                medicId,
                string.Empty,
                string.Empty,
                new Dictionary<string, string>
                {
                    ["type"] = "alert_released",
                    ["alertId"] = alertId.ToString(),
                    ["reason"] = reason
                },
                highPriority: true);

            _logger.LogInformation(
                "[AlertNotifier] Released Medic {MedicUserId} from Alert {AlertId}: {Reason}",
                medicId, alertId, reason);
        }
    }

    /// <summary>
    /// Broadcasts an alert status transition to the alert's SignalR group and sends an FCM update to the requester.
    /// </summary>
    public async Task NotifyAlertStatusChangedAsync(
        EmergencyAlert alert,
        string? medicName,
        string? updatedByUserId,
        CancellationToken ct = default)
    {
        var payload = new
        {
            AlertId = alert.Id.ToString(),
            Status = alert.Status.ToString(),
            MedicName = medicName,
            UpdatedBy = updatedByUserId,
            Timestamp = DateTime.UtcNow
        };

        await _hub.Clients.Group($"alert-{alert.Id}")
            .SendAsync("AlertStatusChanged", payload, ct);

        // Also deliver directly to the accepted medic when someone else (e.g., requester) updates/cancels
        // so the medic is still notified even if their SignalR connection rejoined without group state.
        var notifyAcceptedMedic = !string.IsNullOrEmpty(alert.AcceptedMedicId)
            && !string.Equals(updatedByUserId, alert.AcceptedMedicId, StringComparison.Ordinal);

        if (notifyAcceptedMedic)
        {
            await _hub.Clients.User(alert.AcceptedMedicId!)
                .SendAsync("AlertStatusChanged", payload, ct);
        }

        var (title, body) = alert.Status switch
        {
            AlertStatus.Notified => ("Alert Sent", "Nearby medics have been notified."),
            AlertStatus.Accepted => ("Medic Accepted", $"{medicName ?? "A verified medic"} accepted your alert."),
            AlertStatus.EnRoute => ("Medic En Route", $"{medicName ?? "Your medic"} is on the way."),
            AlertStatus.Arrived => ("Medic Arrived", $"{medicName ?? "Your medic"} has arrived."),
            AlertStatus.Closed => ("Alert Closed", "The emergency alert has been closed."),
            AlertStatus.Cancelled => ("Alert Cancelled", "The emergency alert was cancelled."),
            AlertStatus.FalseAlarm => ("False Alarm", "The alert was closed as a false alarm."),
            _ => ("Alert Update", $"Alert status is now {alert.Status}.")
        };

        await _fcm.SendToUserAsync(
            alert.RequesterId,
            title,
            body,
            new Dictionary<string, string>
            {
                ["type"] = "alert_status",
                ["alertId"] = alert.Id.ToString(),
                ["status"] = alert.Status.ToString(),
                ["medicName"] = medicName ?? string.Empty
            },
            highPriority: alert.Status is AlertStatus.Accepted or AlertStatus.Arrived);

        if (notifyAcceptedMedic && alert.Status is AlertStatus.Cancelled or AlertStatus.FalseAlarm or AlertStatus.Closed)
        {
            var (medicTitle, medicBody) = alert.Status == AlertStatus.FalseAlarm
                ? ("False Alarm", "The requester reported this emergency as a false alarm.")
                : ("Emergency Cancelled", "The requester cancelled this emergency alert.");

            await _fcm.SendToUserAsync(
                alert.AcceptedMedicId!,
                medicTitle,
                medicBody,
                new Dictionary<string, string>
                {
                    ["type"] = "alert_status",
                    ["alertId"] = alert.Id.ToString(),
                    ["status"] = alert.Status.ToString(),
                    ["medicName"] = medicName ?? string.Empty
                },
                highPriority: true);
        }
    }

    /// <summary>
    /// Notifies the requester via SignalR (alert group + direct user) and high-priority FCM
    /// when the accepted medic cancels and the system resumes searching for another medic.
    /// </summary>
    public async Task NotifyMedicCancelledAsync(
        EmergencyAlert alert,
        string? previousMedicName,
        string medicUserId,
        CancellationToken ct = default)
    {
        var payload = new
        {
            AlertId = alert.Id.ToString(),
            Status = alert.Status.ToString(),
            MedicName = (string?)null,
            UpdatedBy = medicUserId,
            Reason = "MedicCancelled",
            Timestamp = DateTime.UtcNow
        };

        await _hub.Clients.Group($"alert-{alert.Id}")
            .SendAsync("AlertStatusChanged", payload, ct);

        await _hub.Clients.User(alert.RequesterId)
            .SendAsync("AlertStatusChanged", payload, ct);

        await _fcm.SendToUserAsync(
            alert.RequesterId,
            "Medic Cancelled",
            $"{previousMedicName ?? "Your medic"} had to cancel. Searching for another nearby medic.",
            new Dictionary<string, string>
            {
                ["type"] = "alert_status",
                ["alertId"] = alert.Id.ToString(),
                ["status"] = alert.Status.ToString(),
                ["reason"] = "MedicCancelled",
                ["medicName"] = string.Empty
            },
            highPriority: true);
    }
}
