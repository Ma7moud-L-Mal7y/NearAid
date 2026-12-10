using Microsoft.EntityFrameworkCore;
using NearAid.Api.Data;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;
using NetTopologySuite.Geometries;

namespace NearAid.Api.Services;

/// <summary>
/// Manages the emergency alert lifecycle: creation at 300 m, expanding search steps,
/// first-accept-wins, privacy-gated coordinates, and location deletion on close/cancel/false-alarm.
/// </summary>
public class AlertLifecycleService
{
    private readonly AppDbContext _db;
    private readonly MedicMatchingService _matching;

    public AlertLifecycleService(AppDbContext db, MedicMatchingService matching)
    {
        _db = db;
        _matching = matching;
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

        if (alert.Status != AlertStatus.Searching || alert.Location is null)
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
                .Where(a => a.Id == alertId && a.Status == AlertStatus.Searching && a.AcceptedMedicId == null)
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

            return (true, true, null, ToResponse(alert, medicUserId, []));
        }

        // InMemory fallback for unit tests.
        var entity = await _db.EmergencyAlerts
            .Include(a => a.AcceptedMedic)
            .FirstOrDefaultAsync(a => a.Id == alertId, ct);

        if (entity is null)
            return (false, false, "Alert not found.", null);

        if (entity.Status != AlertStatus.Searching || entity.AcceptedMedicId is not null)
            return (true, false, "Alert is no longer available.", null);

        entity.Status = AlertStatus.Accepted;
        entity.AcceptedMedicId = medicUserId;
        entity.AcceptedAt = now;
        await _db.SaveChangesAsync(ct);

        await _db.Entry(entity).Reference(a => a.AcceptedMedic).LoadAsync(ct);
        return (true, true, null, ToResponse(entity, medicUserId, []));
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

        await _db.SaveChangesAsync(ct);
        return (true, true, ToResponse(alert, userId, []));
    }

    public async Task<AlertResponse?> GetAlertAsync(int alertId, string viewerUserId, CancellationToken ct = default)
    {
        var alert = await _db.EmergencyAlerts
            .Include(a => a.AcceptedMedic)
            .FirstOrDefaultAsync(a => a.Id == alertId, ct);

        if (alert is null)
            return null;

        List<MatchedMedicDto> matches = [];
        if (alert.Status == AlertStatus.Searching && alert.Location is not null && alert.RequesterId == viewerUserId)
        {
            matches = await _matching.FindNearbyMedicsAsync(
                alert.Location.Y, alert.Location.X, alert.CurrentRadiusMeters, DateTime.UtcNow, ct);
        }

        return ToResponse(alert, viewerUserId, matches);
    }

    private static AlertResponse ToResponse(EmergencyAlert alert, string viewerUserId, List<MatchedMedicDto> matches)
    {
        // Privacy rule: share requester location only with the requester themselves
        // OR with the accepted medic after acceptance (and never after deletion).
        var canSeeLocation = alert.Location is not null &&
            (alert.RequesterId == viewerUserId ||
             (alert.AcceptedMedicId == viewerUserId && alert.Status == AlertStatus.Accepted));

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
            IsLocationDeleted = alert.Location is null,
            CreatedAt = alert.CreatedAt,
            AcceptedAt = alert.AcceptedAt,
            ClosedAt = alert.ClosedAt,
            MatchedMedics = matches
        };
    }
}
