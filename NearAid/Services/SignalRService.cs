using Microsoft.AspNetCore.SignalR.Client;
using NearAid.Shared.Services;
using System.Text.Json;

namespace NearAid.Services;

/// <summary>
/// Authenticated SignalR connection to the AlertHub.
/// </summary>
public class SignalRService : ISignalRService, IAsyncDisposable
{
    private HubConnection? _hub;

    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

    public event Action<VerificationStatusEvent>? OnVerificationStatusChanged;
    public event Action<AlertStatusEvent>? OnAlertStatusChanged;
    public event Action<IncomingAlertEvent>? OnIncomingAlert;
    public event Action<int>? OnAlertReleased;
    public event Action<string>? OnPong;
    public event Action<Exception?>? OnDisconnected;
    public event Action<string?>? OnReconnected;

    public async Task ConnectAsync(string jwtToken)
    {
        if (string.IsNullOrWhiteSpace(jwtToken))
            throw new ArgumentException("JWT token is required.", nameof(jwtToken));

        if (_hub is not null)
        {
            await _hub.DisposeAsync();
        }

        _hub = new HubConnectionBuilder()
            .WithUrl(ApiConfig.AlertHubUrl, options =>
            {
                options.AccessTokenProvider = () => Task.FromResult<string?>(jwtToken);
                options.Headers["ngrok-skip-browser-warning"] = "true";
#if DEBUG
                options.HttpMessageHandlerFactory = _ =>
                    new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback =
                            HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                    };
#endif
            })
            .WithAutomaticReconnect()
            .Build();

        _hub.On<JsonElement>("VerificationStatusChanged", payload =>
        {
            var evt = new VerificationStatusEvent
            {
                Status = payload.TryGetProperty("Status", out var s) ? s.GetString() ?? "" :
                         payload.TryGetProperty("status", out var s2) ? s2.GetString() ?? "" : "",
                Level = payload.TryGetProperty("Level", out var l) ? l.GetString() :
                        payload.TryGetProperty("level", out var l2) ? l2.GetString() : null,
                Reason = payload.TryGetProperty("Reason", out var r) ? r.GetString() :
                         payload.TryGetProperty("reason", out var r2) ? r2.GetString() : null,
                Message = payload.TryGetProperty("Message", out var m) ? m.GetString() ?? "" :
                          payload.TryGetProperty("message", out var m2) ? m2.GetString() ?? "" : "",
                Timestamp = payload.TryGetProperty("Timestamp", out var t) && t.TryGetDateTime(out var dt)
                    ? dt : DateTime.UtcNow
            };
            OnVerificationStatusChanged?.Invoke(evt);
        });

        _hub.On<JsonElement>("AlertStatusChanged", payload =>
        {
            var evt = new AlertStatusEvent
            {
                AlertId = payload.TryGetProperty("AlertId", out var a) ? a.GetString() ?? "" :
                          payload.TryGetProperty("alertId", out var a2) ? a2.GetString() ?? "" : "",
                Status = payload.TryGetProperty("Status", out var s) ? s.GetString() ?? "" :
                         payload.TryGetProperty("status", out var s2) ? s2.GetString() ?? "" : "",
                MedicName = payload.TryGetProperty("MedicName", out var mn) ? mn.GetString() :
                            payload.TryGetProperty("medicName", out var mn2) ? mn2.GetString() : null,
                UpdatedBy = payload.TryGetProperty("UpdatedBy", out var u) ? u.GetString() :
                            payload.TryGetProperty("updatedBy", out var u2) ? u2.GetString() : null,
                Reason = payload.TryGetProperty("Reason", out var rs) ? rs.GetString() :
                         payload.TryGetProperty("reason", out var rs2) ? rs2.GetString() : null,
                Timestamp = payload.TryGetProperty("Timestamp", out var t) && t.TryGetDateTime(out var dt)
                    ? dt : DateTime.UtcNow
            };
            OnAlertStatusChanged?.Invoke(evt);
        });

        _hub.On<JsonElement>("IncomingAlert", payload =>
        {
            var alertId = TryGetInt(payload, "AlertId", "alertId");
            if (alertId <= 0) return;

            var evt = new IncomingAlertEvent
            {
                AlertId = alertId,
                EmergencyType = TryGetString(payload, "EmergencyType", "emergencyType") ?? "Other",
                DistanceMeters = TryGetDouble(payload, "DistanceMeters", "distanceMeters"),
                CreatedAt = payload.TryGetProperty("CreatedAt", out var c) && c.TryGetDateTime(out var dt)
                    ? dt
                    : payload.TryGetProperty("createdAt", out var c2) && c2.TryGetDateTime(out var dt2)
                        ? dt2
                        : DateTime.UtcNow
            };
            OnIncomingAlert?.Invoke(evt);
        });

        _hub.On<JsonElement>("AlertReleased", payload =>
        {
            var alertId = TryGetInt(payload, "AlertId", "alertId");
            if (alertId > 0)
            {
                OnAlertReleased?.Invoke(alertId);
            }
        });

        _hub.On<string>("Pong", message => OnPong?.Invoke(message));
        _hub.Closed += ex => { OnDisconnected?.Invoke(ex); return Task.CompletedTask; };
        _hub.Reconnected += id => { OnReconnected?.Invoke(id); return Task.CompletedTask; };

        await _hub.StartAsync();
    }

    public async Task DisconnectAsync()
    {
        if (_hub is not null)
        {
            await _hub.StopAsync();
            await _hub.DisposeAsync();
            _hub = null;
        }
    }

    public Task PingAsync(string clientName) => _hub is null ? Task.CompletedTask : _hub.InvokeAsync("Ping", clientName);
    public Task JoinAlertAsync(string alertId) => _hub is null ? Task.CompletedTask : _hub.InvokeAsync("JoinAlert", alertId);
    public Task LeaveAlertAsync(string alertId) => _hub is null ? Task.CompletedTask : _hub.InvokeAsync("LeaveAlert", alertId);
    public Task UpdateAlertStatusAsync(string alertId, string status, string? medicName = null) =>
        _hub is null ? Task.CompletedTask : _hub.InvokeAsync("UpdateAlertStatus", alertId, status, medicName);

    public async ValueTask DisposeAsync() => await DisconnectAsync();

    private static string? TryGetString(JsonElement el, string pascal, string camel) =>
        el.TryGetProperty(pascal, out var p) ? p.GetString() :
        el.TryGetProperty(camel, out var c) ? c.GetString() : null;

    private static int TryGetInt(JsonElement el, string pascal, string camel)
    {
        if (el.TryGetProperty(pascal, out var p) && p.TryGetInt32(out var v1)) return v1;
        if (el.TryGetProperty(camel, out var c) && c.TryGetInt32(out var v2)) return v2;
        return 0;
    }

    private static double TryGetDouble(JsonElement el, string pascal, string camel)
    {
        if (el.TryGetProperty(pascal, out var p) && p.TryGetDouble(out var v1)) return v1;
        if (el.TryGetProperty(camel, out var c) && c.TryGetDouble(out var v2)) return v2;
        return 0;
    }
}
