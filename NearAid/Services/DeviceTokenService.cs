using System.Net.Http.Json;
using System.Net.Http.Headers;

namespace NearAid.Services;

/// <summary>
/// Calls the backend POST/DELETE /api/device-token to register/unregister
/// the FCM token for push notifications.
/// Student C – Milestone 2.
/// </summary>
public class DeviceTokenService : IDeviceTokenService
{
    private readonly ISessionService _session;
    private readonly HttpClient _http;

    public DeviceTokenService(ISessionService session)
    {
        _session = session;

        _http = new HttpClient();
#if ANDROID
        // Android emulator: 10.0.2.2 maps to the host machine's localhost
        _http.BaseAddress = new Uri("https://10.0.2.2:5001");
#else
        _http.BaseAddress = new Uri("https://localhost:5001");
#endif
    }

    public async Task RegisterTokenAsync(string fcmToken)
    {
        if (string.IsNullOrWhiteSpace(_session.Token))
            return;

        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _session.Token);

        try
        {
            var response = await _http.PostAsJsonAsync("/api/device-token",
                new { Token = fcmToken, Platform = "Android" });

            if (!response.IsSuccessStatusCode)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[DeviceToken] Register failed: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[DeviceToken] Register error: {ex.Message}");
        }
    }

    public async Task UnregisterTokenAsync(string fcmToken)
    {
        if (string.IsNullOrWhiteSpace(_session.Token))
            return;

        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _session.Token);

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, "/api/device-token")
            {
                Content = JsonContent.Create(new { Token = fcmToken })
            };
            await _http.SendAsync(request);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[DeviceToken] Unregister error: {ex.Message}");
        }
    }
}
