using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;
using NetTopologySuite.Geometries;

namespace NearAid.Api.Services;

/// <summary>
/// Manages the emergency alert lifecycle: creation at 300 m, expanding search steps,
/// first-accept-wins, release of other medics, privacy-gated coordinates,
/// real-time status events, and location deletion on close/cancel/false-alarm.
/// </summary>
public class AlertLifecycleService
{
    private static readonly SemaphoreSlim InMemoryAcceptGate = new(1, 1);

    private readonly AppDbContext _db;
    private readonly MedicMatchingService _matching;
    private readonly AlertNotifier? _notifier;

    public AlertLifecycleService(AppDbContext db, MedicMatchingService matching, AlertNotifier? notifier = null)
    {
        _db = db;
        _matching = matching;
        _notifier = notifier;
    }

    public async Task<AlertResponse> CreateAlertAsync(
        string requesterId,
        double latitude,
        double longitude,
        string? notes,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var alert = new EmergencyAlert
        {
            RequesterId = requesterId,
            Location = new Point(longitude, latitude) { SRID = 4326 },
            Status = AlertStatus.Searching,
            SearchStep = 1,
            CurrentRadiusMeters = MedicMatchingService.GetRadiusForStep(1),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = now,
            LastExpandedAt = now
        };

        _db.EmergencyAlerts.Add(alert);
        await _db.SaveChangesAsync(ct);

        var matches = await _matching.FindNearbyMedicsAsync(latitude, longitude, alert.CurrentRadiusMeters, now, ct);
        await DispatchNewMatchesAsync(alert, matches, ct);

        return ToResponse(alert, requesterId, matches);
    }

    public async Task<(bool Found, bool Expanded, AlertResponse? Response)> ExpandSearchAsync(
        int alertId,
        string callerUserId,
        CancellationToken ct = default)
    {
        var alert = await _db.EmergencyAlerts
            .Include(a => a.AcceptedMedic)
            .FirstOrDefaultAsync(a => a.Id == alertId, ct);

        if (alert is null)
            return (false, false, null);

        if (alert.Status is not (AlertStatus.Searching or AlertStatus.Notified) || alert.Location is null)
            return (true, false, ToResponse(alert, callerUserId, []));

        var maxStep = MedicMatchingService.SearchRadiusStepsMeters.Length;
        if (alert.SearchStep < maxStep)
        {
            alert.SearchStep++;
            alert.CurrentRadiusMeters = MedicMatchingService.GetRadiusForStep(alert.SearchStep);
            alert.LastExpandedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            var matches = await _matching.FindNearbyMedicsAsync(
                alert.Location.Y, alert.Location.X, alert.CurrentRadiusMeters, DateTime.UtcNow, ct);
            await DispatchNewMatchesAsync(alert, matches, ct);

            return (true, true, ToResponse(alert, callerUserId, matches));
        }

        var existingMatches = await _matching.FindNearbyMedicsAsync(
            alert.Location.Y, alert.Location.X, alert.CurrentRadiusMeters, DateTime.UtcNow, ct);
        return (true, false, ToResponse(alert, callerUserId, existingMatches));
    }

    public async Task<(bool Found, bool Accepted, string? Error, AlertResponse? Response)> AcceptAlertAsync(
        int alertId,
        string medicUserId,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        if (_db.Database.IsRelational())
        {
            // Atomic first-accept-wins update at the database level.
            var updatedRows = await _db.EmergencyAlerts
                .Where(a => a.Id == alertId
                    && (a.Status == AlertStatus.Searching || a.Status == AlertStatus.Notified)
                    && a.AcceptedMedicId == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Status, AlertStatus.Accepted)
                    .SetProperty(a => a.AcceptedMedicId, medicUserId)
                    .SetProperty(a => a.AcceptedAt, now), ct);

            var alert = await _db.EmergencyAlerts
                .Include(a => a.AcceptedMedic)
                .FirstOrDefaultAsync(a => a.Id == alertId, ct);

            if (alert is null)
                return (false, false, "Alert not found.", null);

            if (updatedRows == 0)
                return (true, false, "Alert is no longer available.", null);

            await FinalizeAcceptanceAsync(alert, medicUserId, now, ct);
            return (true, true, null, ToResponse(alert, medicUserId, []));
        }

        // InMemory fallback for unit tests (synchronized to mirror relational atomic update).
        await InMemoryAcceptGate.WaitAsync(ct);
        EmergencyAlert? entity;
        try
        {
            entity = await _db.EmergencyAlerts
                .Include(a => a.AcceptedMedic)
                .FirstOrDefaultAsync(a => a.Id == alertId, ct);

            if (entity is null)
                return (false, false, "Alert not found.", null);

            if ((entity.Status is not (AlertStatus.Searching or AlertStatus.Notified)) || entity.AcceptedMedicId is not null)
                return (true, false, "Alert is no longer available.", null);

            entity.Status = AlertStatus.Accepted;
            entity.AcceptedMedicId = medicUserId;
            entity.AcceptedAt = now;
            await _db.SaveChangesAsync(ct);

            await _db.Entry(entity).Reference(a => a.AcceptedMedic).LoadAsync(ct);
        }
        finally
        {
            InMemoryAcceptGate.Release();
        }

        await FinalizeAcceptanceAsync(entity, medicUserId, now, ct);

        return (true, true, null, ToResponse(entity, medicUserId, []));
    }

    public async Task<(bool Found, bool Declined)> DeclineAlertAsync(
        int alertId,
        string medicUserId,
        CancellationToken ct = default)
    {
        var alert = await _db.EmergencyAlerts.FirstOrDefaultAsync(a => a.Id == alertId, ct);
        if (alert is null)
            return (false, false);

        var now = DateTime.UtcNow;
        var recipient = await _db.AlertRecipients
            .FirstOrDefaultAsync(r => r.AlertId == alertId && r.MedicUserId == medicUserId, ct);

        if (recipient is null)
        {
            _db.AlertRecipients.Add(new AlertRecipient
            {
                AlertId = alertId,
                MedicUserId = medicUserId,
                SearchStep = alert.SearchStep,
                DistanceMeters = 0,
                NotifiedAt = now,
                Response = AlertRecipientResponse.Declined,
                RespondedAt = now
            });
        }
        else if (recipient.Response == AlertRecipientResponse.Pending)
        {
            recipient.Response = AlertRecipientResponse.Declined;
            recipient.RespondedAt = now;
        }

        await _db.SaveChangesAsync(ct);
        return (true, true);
    }

    public async Task<(bool Found, bool Allowed, string? Error, AlertResponse? Response)> UpdateProgressStatusAsync(
        int alertId,
        string medicUserId,
        AlertStatus newStatus,
        CancellationToken ct = default)
    {
        var alert = await _db.EmergencyAlerts
            .Include(a => a.AcceptedMedic)
            .FirstOrDefaultAsync(a => a.Id == alertId, ct);

        if (alert is null)
            return (false, false, "Alert not found.", null);

        if (alert.AcceptedMedicId != medicUserId)
            return (true, false, "Only the accepted medic can update progress.", null);

        var validTransition = newStatus switch
        {
            AlertStatus.EnRoute => alert.Status is AlertStatus.Accepted or AlertStatus.EnRoute,
            AlertStatus.Arrived => alert.Status is AlertStatus.Accepted or AlertStatus.EnRoute or AlertStatus.Arrived,
            _ => false
        };

        if (!validTransition)
            return (true, true, $"Cannot transition from {alert.Status} to {newStatus}.", null);

        alert.Status = newStatus;
        await _db.SaveChangesAsync(ct);

        if (_notifier is not null)
        {
            await _notifier.NotifyAlertStatusChangedAsync(alert, alert.AcceptedMedic?.FullName, medicUserId, ct);
        }

        return (true, true, null, ToResponse(alert, medicUserId, []));
    }

    public async Task<(bool Found, bool Allowed, AlertResponse? Response)> CloseAndDeleteLocationAsync(
        int alertId,
        string userId,
        AlertStatus terminalStatus,
        string? reason,
        CancellationToken ct = default)
    {
        var alert = await _db.EmergencyAlerts
            .Include(a => a.AcceptedMedic)
            .FirstOrDefaultAsync(a => a.Id == alertId, ct);

        if (alert is null)
            return (false, false, null);

        var isParticipant = alert.RequesterId == userId || alert.AcceptedMedicId == userId;
        if (!isParticipant)
            return (true, false, null);

        var now = DateTime.UtcNow;
        alert.Status = terminalStatus;
        alert.CancellationReason = string.IsNullOrWhiteSpace(reason) ? alert.CancellationReason : reason.Trim();
        alert.ClosedAt ??= now;

        // Privacy requirement: delete incident location data once the event ends.
        alert.Location = null;
        alert.LocationDeletedAt ??= now;

        var pendingRecipients = await _db.AlertRecipients
            .Where(r => r.AlertId == alertId && r.Response == AlertRecipientResponse.Pending)
            .ToListAsync(ct);

        var releasedIds = new List<string>();
        foreach (var r in pendingRecipients)
        {
            r.Response = AlertRecipientResponse.Released;
            r.RespondedAt = now;
            releasedIds.Add(r.MedicUserId);
        }

        await _db.SaveChangesAsync(ct);

        if (_notifier is not null)
        {
            if (releasedIds.Count > 0)
            {
                await _notifier.ReleaseOtherMedicsAsync(alertId, releasedIds, $"Alert {terminalStatus}", ct);
            }
            await _notifier.NotifyAlertStatusChangedAsync(alert, alert.AcceptedMedic?.FullName, userId, ct);
        }

        return (true, true, ToResponse(alert, userId, []));
    }

    /// <summary>
    /// Handles cancellation by the accepted medic (no penalty): keeps the emergency active
    /// with its location intact, marks the cancelling medic as declined, resets status to Searching,
    /// and notifies the requester that the search has resumed.
    /// </summary>
    public async Task<(bool Found, bool Allowed, AlertResponse? Response)> MedicCancelAlertAsync(
        int alertId,
        string medicUserId,
        string? reason,
        CancellationToken ct = default)
    {
        var alert = await _db.EmergencyAlerts
            .Include(a => a.AcceptedMedic)
            .FirstOrDefaultAsync(a => a.Id == alertId, ct);

        if (alert is null)
            return (false, false, null);

        if (alert.AcceptedMedicId != medicUserId)
            return (true, false, null);

        if (alert.Status is AlertStatus.Closed or AlertStatus.Cancelled or AlertStatus.FalseAlarm)
            return (true, true, ToResponse(alert, medicUserId, []));

        var now = DateTime.UtcNow;
        var previousMedicName = alert.AcceptedMedic?.FullName;

        alert.Status = AlertStatus.Searching;
        alert.AcceptedMedicId = null;
        alert.AcceptedMedic = null;
        alert.AcceptedAt = null;
        alert.LastExpandedAt = now;

        var recipient = await _db.AlertRecipients
            .FirstOrDefaultAsync(r => r.AlertId == alertId && r.MedicUserId == medicUserId, ct);

        if (recipient is null)
        {
            _db.AlertRecipients.Add(new AlertRecipient
            {
                AlertId = alertId,
                MedicUserId = medicUserId,
                SearchStep = alert.SearchStep,
                DistanceMeters = 0,
                NotifiedAt = now,
                Response = AlertRecipientResponse.Declined,
                RespondedAt = now
            });
        }
        else
        {
            recipient.Response = AlertRecipientResponse.Declined;
            recipient.RespondedAt = now;
        }

        await _db.SaveChangesAsync(ct);

        List<MatchedMedicDto> matches = [];
        if (alert.Location is not null)
        {
            matches = await _matching.FindNearbyMedicsAsync(
                alert.Location.Y, alert.Location.X, alert.CurrentRadiusMeters, now, ct);
            await RedispatchToNearbyMedicsAsync(alert, matches, now, ct);
        }

        if (_notifier is not null)
        {
            await _notifier.NotifyMedicCancelledAsync(alert, previousMedicName, medicUserId, ct);
        }

        return (true, true, ToResponse(alert, medicUserId, matches));
    }

    private async Task RedispatchToNearbyMedicsAsync(
        EmergencyAlert alert,
        List<MatchedMedicDto> matches,
        DateTime now,
        CancellationToken ct)
    {
        if (matches.Count == 0)
            return;

        var existingByMedic = await _db.AlertRecipients
            .Where(r => r.AlertId == alert.Id)
            .ToDictionaryAsync(r => r.MedicUserId, StringComparer.Ordinal, ct);

        var toNotify = new List<MatchedMedicDto>();
        foreach (var match in matches)
        {
            if (existingByMedic.TryGetValue(match.MedicUserId, out var existing))
            {
                // Re-activate medics who were only released because the first medic accepted.
                // Never re-notify medics who explicitly declined (including the medic who just cancelled).
                if (existing.Response == AlertRecipientResponse.Released)
                {
                    existing.Response = AlertRecipientResponse.Pending;
                    existing.RespondedAt = null;
                    existing.NotifiedAt = now;
                    existing.DistanceMeters = match.DistanceMeters;
                    existing.SearchStep = alert.SearchStep;
                    toNotify.Add(match);
                }
            }
            else
            {
                _db.AlertRecipients.Add(new AlertRecipient
                {
                    AlertId = alert.Id,
                    MedicUserId = match.MedicUserId,
                    SearchStep = alert.SearchStep,
                    DistanceMeters = match.DistanceMeters,
                    NotifiedAt = now,
                    Response = AlertRecipientResponse.Pending
                });
                toNotify.Add(match);
            }
        }

        if (toNotify.Count == 0)
            return;

        if (alert.Status == AlertStatus.Searching)
        {
            alert.Status = AlertStatus.Notified;
        }

        await _db.SaveChangesAsync(ct);

        if (_notifier is not null)
        {
            await _notifier.NotifyIncomingMedicsAsync(alert, toNotify, ct);
        }
    }

    public async Task<AlertResponse?> GetAlertAsync(int alertId, string viewerUserId, CancellationToken ct = default)
    {
        var alert = await _db.EmergencyAlerts
            .Include(a => a.AcceptedMedic)
            .FirstOrDefaultAsync(a => a.Id == alertId, ct);

        if (alert is null)
            return null;

        List<MatchedMedicDto> matches = [];
        if (alert.Status is AlertStatus.Searching or AlertStatus.Notified && alert.Location is not null && alert.RequesterId == viewerUserId)
        {
            matches = await _matching.FindNearbyMedicsAsync(
                alert.Location.Y, alert.Location.X, alert.CurrentRadiusMeters, DateTime.UtcNow, ct);
        }

        return ToResponse(alert, viewerUserId, matches);
    }

    public async Task<List<IncomingAlertDto>> GetIncomingAlertsForMedicAsync(string medicUserId, CancellationToken ct = default)
    {
        var pending = await _db.AlertRecipients
            .Include(r => r.Alert)
            .Where(r => r.MedicUserId == medicUserId
                && r.Response == AlertRecipientResponse.Pending
                && (r.Alert.Status == AlertStatus.Searching || r.Alert.Status == AlertStatus.Notified))
            .OrderByDescending(r => r.Alert.CreatedAt)
            .ToListAsync(ct);

        return pending.Select(r => new IncomingAlertDto
        {
            AlertId = r.AlertId,
            Status = r.Alert.Status.ToString(),
            DistanceMeters = r.DistanceMeters,
            RadiusMeters = r.Alert.CurrentRadiusMeters,
            CreatedAt = r.Alert.CreatedAt,
            ExpiresAt = r.Alert.CreatedAt.AddMinutes(5),
            Notes = r.Alert.Notes
        }).ToList();
    }

    internal async Task DispatchNewMatchesAsync(EmergencyAlert alert, List<MatchedMedicDto> matches, CancellationToken ct)
    {
        if (matches.Count == 0)
            return;

        var existingMedicIds = await _db.AlertRecipients
            .Where(r => r.AlertId == alert.Id)
            .Select(r => r.MedicUserId)
            .ToListAsync(ct);

        var existingSet = existingMedicIds.ToHashSet(StringComparer.Ordinal);
        var newMatches = matches.Where(m => !existingSet.Contains(m.MedicUserId)).ToList();
        if (newMatches.Count == 0)
            return;

        var now = DateTime.UtcNow;
        foreach (var m in newMatches)
        {
            _db.AlertRecipients.Add(new AlertRecipient
            {
                AlertId = alert.Id,
                MedicUserId = m.MedicUserId,
                SearchStep = alert.SearchStep,
                DistanceMeters = m.DistanceMeters,
                NotifiedAt = now,
                Response = AlertRecipientResponse.Pending
            });
        }

        var statusChangedToNotified = false;
        if (alert.Status == AlertStatus.Searching)
        {
            alert.Status = AlertStatus.Notified;
            statusChangedToNotified = true;
        }

        await _db.SaveChangesAsync(ct);

        if (_notifier is not null)
        {
            await _notifier.NotifyIncomingMedicsAsync(alert, newMatches, ct);
            if (statusChangedToNotified)
            {
                await _notifier.NotifyAlertStatusChangedAsync(alert, null, alert.RequesterId, ct);
            }
        }
    }

    private async Task FinalizeAcceptanceAsync(EmergencyAlert alert, string acceptingMedicId, DateTime now, CancellationToken ct)
    {
        var recipients = await _db.AlertRecipients
            .Where(r => r.AlertId == alert.Id)
            .ToListAsync(ct);

        var acceptingRow = recipients.FirstOrDefault(r => r.MedicUserId == acceptingMedicId);
        if (acceptingRow is not null)
        {
            acceptingRow.Response = AlertRecipientResponse.Accepted;
            acceptingRow.RespondedAt = now;
        }

        var releasedIds = new List<string>();
        foreach (var r in recipients)
        {
            if (r.MedicUserId != acceptingMedicId && r.Response == AlertRecipientResponse.Pending)
            {
                r.Response = AlertRecipientResponse.Released;
                r.RespondedAt = now;
                releasedIds.Add(r.MedicUserId);
            }
        }

        if (recipients.Count > 0)
        {
            await _db.SaveChangesAsync(ct);
        }

        if (_notifier is not null)
        {
            if (releasedIds.Count > 0)
            {
                await _notifier.ReleaseOtherMedicsAsync(alert.Id, releasedIds, "Accepted by another medic", ct);
            }
            await _notifier.NotifyAlertStatusChangedAsync(alert, alert.AcceptedMedic?.FullName, acceptingMedicId, ct);
        }
    }

    private static AlertResponse ToResponse(EmergencyAlert alert, string viewerUserId, List<MatchedMedicDto> matches)
    {
        // Privacy rule: share requester location only with the requester themselves
        // OR with the accepted medic while active (and never after deletion).
        var canSeeLocation = alert.Location is not null &&
            (alert.RequesterId == viewerUserId ||
             (alert.AcceptedMedicId == viewerUserId &&
              alert.Status is AlertStatus.Accepted or AlertStatus.EnRoute or AlertStatus.Arrived));

        return new AlertResponse
        {
            AlertId = alert.Id,
            Status = alert.Status,
            CurrentRadiusMeters = alert.CurrentRadiusMeters,
            SearchStep = alert.SearchStep,
            RequesterLat = canSeeLocation ? alert.Location!.Y : null,
            RequesterLon = canSeeLocation ? alert.Location!.X : null,
            AcceptedMedicId = alert.AcceptedMedicId,
            AcceptedMedicName = alert.AcceptedMedic?.FullName,
            Notes = alert.Notes,
            CancellationReason = alert.CancellationReason,
            IsLocationDeleted = alert.LocationDeletedAt is not null,
            CreatedAt = alert.CreatedAt,
            AcceptedAt = alert.AcceptedAt,
            ClosedAt = alert.ClosedAt,
            MatchedMedics = matches
        };
    }
}
