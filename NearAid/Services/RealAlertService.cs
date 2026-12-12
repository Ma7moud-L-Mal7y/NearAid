using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using NearAid.Shared.DTOs;
using NearAid.Shared.Enums;
using NearAid.Shared.Services;

namespace NearAid.Services;

/// <summary>
/// Student C – Milestone 3: real HTTP + SignalR implementation of <see cref="IAlertService"/>.
/// Connects to /api/alerts/* and joins/leaves SignalR alert-{id} groups for live status updates.
/// </summary>
public class RealAlertService : IAlertService, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISessionService _session;
    private readonly ISignalRService _signalR;
    private readonly INavigationService _navigation;
    private readonly HttpClient _http;
    private int _handling401;

    public RealAlertService(
        ISessionService session,
        ISignalRService signalR,
        INavigationService navigation)
    {
        _session = session;
        _signalR = signalR;
        _navigation = navigation;
        _http = ApiHttpClientFactory.Create();

        _signalR.OnIncomingAlert += HandleSignalRIncomingAlert;
        _signalR.OnAlertReleased += HandleSignalRAlertReleased;
        _signalR.OnAlertStatusChanged += HandleSignalRStatusChanged;
    }

    public event Action<AlertResponse>? AlertChanged;
    public event Action<IncomingAlertEvent>? IncomingAlert;

    public async Task<AlertResponse> CreateAlertAsync(double latitude, double longitude, string? notes = null, CancellationToken ct = default)
    {
        await _session.LoadSessionAsync();
        ApplyAuth();
        var response = await _http.PostAsJsonAsync("/api/alerts", new CreateAlertRequest
        {
            Latitude = latitude,
            Longitude = longitude,
            Notes = notes
        }, JsonOptions, ct);

        await EnsureAuthorizedAsync(response);
        if (response.StatusCode == HttpStatusCode.Forbidden)
            throw new InvalidOperationException("Only Requester (Bystander) accounts can send help requests. Sign out and sign in as a Requester.");

        response.EnsureSuccessStatusCode();

        var alert = await response.Content.ReadFromJsonAsync<AlertResponse>(JsonOptions, ct)
            ?? throw new InvalidOperationException("Empty alert response from server.");

        await TryJoinGroupAsync(alert.AlertId);
        AlertChanged?.Invoke(alert);
        return alert;
    }

    public async Task<AlertResponse?> GetAlertAsync(int id, CancellationToken ct = default)
    {
        ApplyAuth();
        var response = await _http.GetAsync($"/api/alerts/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureAuthorizedAsync(response);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<AlertResponse>(JsonOptions, ct);
    }

    public async Task<AlertActionResult> AcceptAlertAsync(int id, CancellationToken ct = default)
    {
        ApplyAuth();
        var response = await _http.PostAsync($"/api/alerts/{id}/accept", null, ct);

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            var message = TryExtractMessage(body) ?? "This alert was already taken by another medic.";
            return AlertActionResult.Fail(message);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
            return AlertActionResult.Fail("Alert not found.");

        await EnsureAuthorizedAsync(response);
        if (!response.IsSuccessStatusCode)
            return AlertActionResult.Fail($"Could not accept alert ({(int)response.StatusCode}).");

        var alert = await response.Content.ReadFromJsonAsync<AlertResponse>(JsonOptions, ct);
        if (alert is null)
            return AlertActionResult.Fail("Invalid server response.");

        await TryJoinGroupAsync(alert.AlertId);
        AlertChanged?.Invoke(alert);
        return AlertActionResult.Ok(alert);
    }

    public async Task<AlertActionResult> DeclineAlertAsync(int id, CancellationToken ct = default)
    {
        ApplyAuth();
        var response = await _http.PostAsync($"/api/alerts/{id}/decline", null, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return AlertActionResult.Fail("Alert not found.");

        await EnsureAuthorizedAsync(response);
        if (!response.IsSuccessStatusCode)
            return AlertActionResult.Fail($"Could not decline alert ({(int)response.StatusCode}).");

        return AlertActionResult.Ok(new AlertResponse { AlertId = id, Status = AlertStatus.Notified });
    }

    public Task<AlertResponse> MarkEnRouteAsync(int id, CancellationToken ct = default)
        => PostStatusActionAsync($"/api/alerts/{id}/en-route", null, leaveGroup: false, ct);

    public Task<AlertResponse> MarkArrivedAsync(int id, CancellationToken ct = default)
        => PostStatusActionAsync($"/api/alerts/{id}/arrived", null, leaveGroup: false, ct);

    public Task<AlertResponse> CompleteAsync(int id, string? reason = null, CancellationToken ct = default)
        => PostStatusActionAsync($"/api/alerts/{id}/complete", new CancelAlertRequest { Reason = reason }, leaveGroup: true, ct);

    public Task<AlertResponse> CancelAsync(int id, string? reason = null, CancellationToken ct = default)
        => PostStatusActionAsync($"/api/alerts/{id}/cancel", new CancelAlertRequest { Reason = reason }, leaveGroup: true, ct);

    public Task<AlertResponse> ReportFalseAlarmAsync(int id, string? reason = null, CancellationToken ct = default)
        => PostStatusActionAsync($"/api/alerts/{id}/false-alarm", new CancelAlertRequest { IsFalseAlarm = true, Reason = reason }, leaveGroup: true, ct);

    public async Task<IReadOnlyList<IncomingAlertDto>> GetIncomingAlertsAsync(CancellationToken ct = default)
    {
        ApplyAuth();
        var response = await _http.GetAsync("/api/alerts/incoming", ct);
        await EnsureAuthorizedAsync(response);
        if (!response.IsSuccessStatusCode)
            return [];

        return await response.Content.ReadFromJsonAsync<List<IncomingAlertDto>>(JsonOptions, ct) ?? [];
    }

    private async Task<AlertResponse> PostStatusActionAsync(string url, object? body, bool leaveGroup, CancellationToken ct)
    {
        ApplyAuth();
        HttpResponseMessage response = body is null
            ? await _http.PostAsync(url, null, ct)
            : await _http.PostAsJsonAsync(url, body, JsonOptions, ct);

        await EnsureAuthorizedAsync(response);
        response.EnsureSuccessStatusCode();

        var alert = await response.Content.ReadFromJsonAsync<AlertResponse>(JsonOptions, ct)
            ?? throw new InvalidOperationException("Empty alert response from server.");

        if (leaveGroup)
        {
            await TryLeaveGroupAsync(alert.AlertId);
        }

        AlertChanged?.Invoke(alert);
        return alert;
    }

    private void ApplyAuth() => ApiHttpClientFactory.ApplyBearerToken(_http, _session.Token);

    private async Task EnsureAuthorizedAsync(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return;

        if (Interlocked.Exchange(ref _handling401, 1) == 1)
            return;

        try
        {
            await _session.ClearSessionAsync();
            if (_signalR.IsConnected)
                await _signalR.DisconnectAsync();

            try
            {
                await MainThread.InvokeOnMainThreadAsync(() => _navigation.GoToAsync($"//{Routes.SignIn}"));
            }
            catch
            {
                // Ignore in non-UI/unit-test context
            }
        }
        finally
        {
            Interlocked.Exchange(ref _handling401, 0);
        }
    }

    private async Task TryJoinGroupAsync(int alertId)
    {
        if (!_signalR.IsConnected || alertId <= 0) return;
        try { await _signalR.JoinAlertAsync(alertId.ToString()); } catch { }
    }

    private async Task TryLeaveGroupAsync(int alertId)
    {
        if (!_signalR.IsConnected || alertId <= 0) return;
        try { await _signalR.LeaveAlertAsync(alertId.ToString()); } catch { }
    }

    private void HandleSignalRIncomingAlert(IncomingAlertEvent evt) => IncomingAlert?.Invoke(evt);

    private void HandleSignalRAlertReleased(int alertId)
    {
        AlertChanged?.Invoke(new AlertResponse
        {
            AlertId = alertId,
            Status = AlertStatus.Cancelled
        });
    }

    private void HandleSignalRStatusChanged(AlertStatusEvent evt)
    {
        if (!int.TryParse(evt.AlertId, out var alertId)) return;
        if (!Enum.TryParse<AlertStatus>(evt.Status, ignoreCase: true, out var status)) return;

        AlertChanged?.Invoke(new AlertResponse
        {
            AlertId = alertId,
            Status = status,
            AcceptedMedicName = evt.MedicName
        });
    }

    private static string? TryExtractMessage(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("message", out var msg))
                return msg.GetString();
            if (doc.RootElement.TryGetProperty("Message", out var msg2))
                return msg2.GetString();
        }
        catch { }
        return null;
    }

    public void Dispose()
    {
        _signalR.OnIncomingAlert -= HandleSignalRIncomingAlert;
        _signalR.OnAlertReleased -= HandleSignalRAlertReleased;
        _signalR.OnAlertStatusChanged -= HandleSignalRStatusChanged;
        _http.Dispose();
    }
}
