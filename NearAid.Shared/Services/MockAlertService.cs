using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;

namespace NearAid.Shared.Services;

/// <summary>
/// In-app mock alert lifecycle for demo/testing without backend.
/// </summary>
public class MockAlertService : IAlertService, IDisposable
{
    private readonly object _gate = new();
    private readonly Dictionary<int, AlertResponse> _alerts = new();
    private readonly Dictionary<int, CancellationTokenSource> _progressions = new();
    private int _nextId = 1000;

    public TimeSpan StepDelay { get; set; } = TimeSpan.FromSeconds(3);
    public string MockMedicName { get; set; } = "Nearby medic";

    public event Action<AlertResponse>? AlertChanged;
    public event Action<IncomingAlertEvent>? IncomingAlert;

    public Task<AlertResponse> CreateAlertAsync(double latitude, double longitude, string? notes = null, CancellationToken ct = default)
    {
        AlertResponse alert;
        lock (_gate)
        {
            var id = ++_nextId;
            alert = new AlertResponse
            {
                AlertId = id,
                Status = AlertStatus.Searching,
                SearchStep = 1,
                CurrentRadiusMeters = 300,
                RequesterLat = latitude,
                RequesterLon = longitude,
                Notes = notes,
                CreatedAt = DateTime.UtcNow,
                IsLocationDeleted = false
            };
            _alerts[id] = alert;
            StartProgression(id);
        }

        Raise(alert);
        RaiseIncoming(alert);
        return Task.FromResult(Clone(alert));
    }

    /// <summary>DEBUG/demo helper: simulate an incoming alert for the medic view.</summary>
    public AlertResponse SimulateIncomingAlert(string emergencyType = "Other", double distanceMeters = 240)
    {
        AlertResponse alert;
        lock (_gate)
        {
            var id = ++_nextId;
            alert = new AlertResponse
            {
                AlertId = id,
                Status = AlertStatus.Searching,
                SearchStep = 1,
                CurrentRadiusMeters = 300,
                RequesterLat = 30.0444,
                RequesterLon = 31.2357,
                Notes = emergencyType,
                CreatedAt = DateTime.UtcNow,
                IsLocationDeleted = false
            };
            _alerts[id] = alert;
        }
        Raise(alert);
        IncomingAlert?.Invoke(new IncomingAlertEvent
        {
            AlertId = alert.AlertId,
            EmergencyType = emergencyType,
            DistanceMeters = distanceMeters,
            CreatedAt = alert.CreatedAt
        });
        return Clone(alert);
    }

    /// <summary>DEBUG/demo helper: force an alert into already-taken/cancelled states.</summary>
    public void SimulateAlertTaken(int id) => ForceTerminal(id, AlertStatus.Accepted, taken: true);
    public void SimulateAlertCancelled(int id) => ForceTerminal(id, AlertStatus.Cancelled, taken: false);

    public Task<AlertResponse?> GetAlertAsync(int id, CancellationToken ct = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_alerts.TryGetValue(id, out var alert) ? Clone(alert) : null);
        }
    }

    public Task<AlertActionResult> AcceptAlertAsync(int id, CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (!_alerts.TryGetValue(id, out var alert))
                return Task.FromResult(AlertActionResult.Fail("Alert not found."));

            if (alert.Status is AlertStatus.Cancelled or AlertStatus.Closed or AlertStatus.FalseAlarm)
                return Task.FromResult(AlertActionResult.Fail("This alert is no longer active.", Clone(alert)));

            if (alert.Status is AlertStatus.Accepted or AlertStatus.EnRoute or AlertStatus.Arrived && alert.AcceptedMedicId != "mock-medic")
                return Task.FromResult(AlertActionResult.Fail("This alert was already taken by another medic.", Clone(alert)));

            if (alert.Status == AlertStatus.Accepted && alert.AcceptedMedicId == "mock-medic")
                return Task.FromResult(AlertActionResult.Ok(Clone(alert)));

            if (alert.Status is not (AlertStatus.Searching or AlertStatus.Created))
                return Task.FromResult(AlertActionResult.Fail("This alert can no longer be accepted.", Clone(alert)));

            CancelProgression(id);
            alert.Status = AlertStatus.Accepted;
            alert.AcceptedMedicId = "mock-medic";
            alert.AcceptedMedicName = MockMedicName;
            alert.AcceptedAt = DateTime.UtcNow;
            _alerts[id] = alert;
            Raise(alert);
            return Task.FromResult(AlertActionResult.Ok(Clone(alert)));
        }
    }

    public Task<AlertActionResult> DeclineAlertAsync(int id, CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (!_alerts.TryGetValue(id, out var alert))
                return Task.FromResult(AlertActionResult.Fail("Alert not found."));

            if (alert.Status is AlertStatus.Cancelled or AlertStatus.Closed or AlertStatus.FalseAlarm)
                return Task.FromResult(AlertActionResult.Fail("This alert is no longer active.", Clone(alert)));

            if (alert.Status is AlertStatus.Accepted or AlertStatus.EnRoute or AlertStatus.Arrived)
                return Task.FromResult(AlertActionResult.Fail("This alert was already taken by another medic.", Clone(alert)));

            // Decline locally: keep alert available for others; requester flow continues.
            return Task.FromResult(AlertActionResult.Ok(Clone(alert)));
        }
    }

    public Task<AlertResponse> MarkEnRouteAsync(int id, CancellationToken ct = default)
        => TransitionAsync(id, AlertStatus.EnRoute, a =>
        {
            a.AcceptedMedicId ??= "mock-medic";
            a.AcceptedMedicName ??= MockMedicName;
        });

    public Task<AlertResponse> MarkArrivedAsync(int id, CancellationToken ct = default)
        => TransitionAsync(id, AlertStatus.Arrived);

    public Task<AlertResponse> CompleteAsync(int id, string? reason = null, CancellationToken ct = default)
        => CloseAsync(id, AlertStatus.Closed, reason);

    public Task<AlertResponse> CancelAsync(int id, string? reason = null, CancellationToken ct = default)
        => CloseAsync(id, AlertStatus.Cancelled, reason);

    public Task<AlertResponse> ReportFalseAlarmAsync(int id, string? reason = null, CancellationToken ct = default)
        => CloseAsync(id, AlertStatus.FalseAlarm, reason);

    private Task<AlertResponse> TransitionAsync(int id, AlertStatus status, Action<AlertResponse>? mutate = null)
    {
        AlertResponse alert;
        lock (_gate)
        {
            if (!_alerts.TryGetValue(id, out var found)) throw new InvalidOperationException("Alert not found.");
            alert = found;
            CancelProgression(id);
            alert.Status = status;
            mutate?.Invoke(alert);
            _alerts[id] = alert;
        }
        Raise(alert);
        return Task.FromResult(Clone(alert));
    }

    private Task<AlertResponse> CloseAsync(int id, AlertStatus status, string? reason)
    {
        AlertResponse alert;
        lock (_gate)
        {
            if (!_alerts.TryGetValue(id, out var found)) throw new InvalidOperationException("Alert not found.");
            alert = found;
            CancelProgression(id);
            alert.Status = status;
            alert.ClosedAt = DateTime.UtcNow;
            alert.RequesterLat = null;
            alert.RequesterLon = null;
            alert.IsLocationDeleted = true;
            if (!string.IsNullOrWhiteSpace(reason)) alert.CancellationReason = reason;
            _alerts[id] = alert;
        }
        Raise(alert);
        return Task.FromResult(Clone(alert));
    }

    private void StartProgression(int id)
    {
        var cts = new CancellationTokenSource();
        _progressions[id] = cts;
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(StepDelay, cts.Token);
                Update(id, a => { if (a.Status == AlertStatus.Searching) { a.SearchStep = 2; a.CurrentRadiusMeters = 600; } });

                await Task.Delay(StepDelay, cts.Token);
                Update(id, a =>
                {
                    if (a.Status == AlertStatus.Searching)
                    {
                        a.Status = AlertStatus.Accepted;
                        a.AcceptedMedicId = "mock-medic";
                        a.AcceptedMedicName = MockMedicName;
                        a.AcceptedAt = DateTime.UtcNow;
                    }
                });

                await Task.Delay(StepDelay, cts.Token);
                Update(id, a => { if (a.Status == AlertStatus.Accepted) a.Status = AlertStatus.EnRoute; });

                await Task.Delay(StepDelay, cts.Token);
                Update(id, a => { if (a.Status == AlertStatus.EnRoute) a.Status = AlertStatus.Arrived; });

                await Task.Delay(StepDelay, cts.Token);
                Update(id, a =>
                {
                    if (a.Status == AlertStatus.Arrived)
                    {
                        a.Status = AlertStatus.Closed;
                        a.ClosedAt = DateTime.UtcNow;
                        a.RequesterLat = null;
                        a.RequesterLon = null;
                        a.IsLocationDeleted = true;
                    }
                });
            }
            catch (OperationCanceledException) { }
        });
    }

    private void Update(int id, Action<AlertResponse> mutate)
    {
        AlertResponse? snapshot = null;
        lock (_gate)
        {
            if (!_alerts.TryGetValue(id, out var alert)) return;
            mutate(alert);
            _alerts[id] = alert;
            snapshot = Clone(alert);
        }
        if (snapshot is not null) Raise(snapshot);
    }

    private void ForceTerminal(int id, AlertStatus status, bool taken)
    {
        AlertResponse? snapshot = null;
        lock (_gate)
        {
            if (!_alerts.TryGetValue(id, out var alert)) return;
            CancelProgression(id);
            alert.Status = status;
            if (taken)
            {
                alert.AcceptedMedicId = "other-medic";
                alert.AcceptedMedicName = "Another medic";
                alert.AcceptedAt = DateTime.UtcNow;
            }
            else
            {
                alert.ClosedAt = DateTime.UtcNow;
                alert.RequesterLat = null;
                alert.RequesterLon = null;
                alert.IsLocationDeleted = true;
            }
            _alerts[id] = alert;
            snapshot = Clone(alert);
        }
        if (snapshot is not null) Raise(snapshot);
    }

    private void CancelProgression(int id)
    {
        if (_progressions.TryGetValue(id, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
            _progressions.Remove(id);
        }
    }

    private void Raise(AlertResponse alert) => AlertChanged?.Invoke(Clone(alert));
    private void RaiseIncoming(AlertResponse alert) => IncomingAlert?.Invoke(new IncomingAlertEvent
    {
        AlertId = alert.AlertId,
        EmergencyType = string.IsNullOrWhiteSpace(alert.Notes) ? "Other" : alert.Notes!,
        DistanceMeters = 240,
        CreatedAt = alert.CreatedAt
    });

    private static AlertResponse Clone(AlertResponse a) => new()
    {
        AlertId = a.AlertId,
        Status = a.Status,
        CurrentRadiusMeters = a.CurrentRadiusMeters,
        SearchStep = a.SearchStep,
        RequesterLat = a.RequesterLat,
        RequesterLon = a.RequesterLon,
        AcceptedMedicId = a.AcceptedMedicId,
        AcceptedMedicName = a.AcceptedMedicName,
        Notes = a.Notes,
        CancellationReason = a.CancellationReason,
        IsLocationDeleted = a.IsLocationDeleted,
        CreatedAt = a.CreatedAt,
        AcceptedAt = a.AcceptedAt,
        ClosedAt = a.ClosedAt,
        MatchedMedics = a.MatchedMedics.ToList()
    };

    public void Dispose()
    {
        lock (_gate)
        {
            foreach (var cts in _progressions.Values) { cts.Cancel(); cts.Dispose(); }
            _progressions.Clear();
        }
    }
}
