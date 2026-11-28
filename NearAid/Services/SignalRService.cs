using Microsoft.AspNetCore.SignalR.Client;
using System.Text.Json;

namespace NearAid.Services;

/// <summary>
/// Manages the authenticated SignalR connection to the AlertHub on the backend.
/// Student C – Milestone 2.
///
/// The connection uses the JWT token passed as a query string parameter
/// (standard pattern for SignalR WebSocket auth).
///
/// Automatically reconnects on connection loss.
/// </summary>
public class SignalRService : ISignalRService, IAsyncDisposable
{
    private HubConnection? _hub;
    private readonly string _baseUrl;

    public bool IsConnected => _hub?.State == HubConnectionState.Connected;

    public event Action<VerificationStatusEvent>? OnVerificationStatusChanged;
    public event Action<AlertStatusEvent>? OnAlertStatusChanged;
    public event Action<string>? OnPong;
    public event Action<Exception?>? OnDisconnected;
    public event Action<string?>? OnReconnected;

    public SignalRService()
    {
        // TODO: move to configuration / appsettings
        // Use 10.0.2.2 on Android emulator to reach the host machine's localhost
#if ANDROID
        _baseUrl = "https://10.0.2.2:5001";
#else
        _baseUrl = "https://localhost:5001";
#endif
    }

    public async Task ConnectAsync(string jwtToken)
    {
        if (_hub is not null)
        {
            await _hub.DisposeAsync();
        }

        _hub = new HubConnectionBuilder()
            .WithUrl($"{_baseUrl}/hubs/alert", options =>
            {
                // Pass JWT as query string for WebSocket authentication
                options.AccessTokenProvider = () => Task.FromResult<string?>(jwtToken);

                // Allow self-signed certs in development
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

        // --- Register event handlers ---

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
                Timestamp = payload.TryGetProperty("Timestamp", out var t) && t.TryGetDateTime(out var dt)
                    ? dt : DateTime.UtcNow
            };
            OnAlertStatusChanged?.Invoke(evt);
        });

        _hub.On<string>("Pong", message =>
        {
            OnPong?.Invoke(message);
        });

        _hub.On<string>("JoinedAlert", alertId =>
        {
            System.Diagnostics.Debug.WriteLine($"[SignalR] Joined alert group: {alertId}");
        });

        _hub.Closed += ex =>
        {
            OnDisconnected?.Invoke(ex);
            return Task.CompletedTask;
        };

        _hub.Reconnected += connectionId =>
        {
            OnReconnected?.Invoke(connectionId);
            return Task.CompletedTask;
        };

        // --- Connect ---
        await _hub.StartAsync();
        System.Diagnostics.Debug.WriteLine("[SignalR] Connected to AlertHub.");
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

    public async Task PingAsync(string clientName)
    {
        if (_hub is not null)
            await _hub.InvokeAsync("Ping", clientName);
    }

    public async Task JoinAlertAsync(string alertId)
    {
        if (_hub is not null)
            await _hub.InvokeAsync("JoinAlert", alertId);
    }

    public async Task LeaveAlertAsync(string alertId)
    {
        if (_hub is not null)
            await _hub.InvokeAsync("LeaveAlert", alertId);
    }

    public async Task UpdateAlertStatusAsync(string alertId, string status, string? medicName = null)
    {
        if (_hub is not null)
            await _hub.InvokeAsync("UpdateAlertStatus", alertId, status, medicName);
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
    }
}
