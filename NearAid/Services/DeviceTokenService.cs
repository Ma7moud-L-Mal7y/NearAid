using System.Net.Http.Json;

namespace NearAid.Services;

/// <summary>
/// Registers/unregisters the device FCM token with the backend.
/// </summary>
public class DeviceTokenService : IDeviceTokenService
{
    private readonly HttpClient _http = ApiHttpClientFactory.Create();

    public async Task RegisterCurrentTokenAsync(string jwtToken)
    {
        var fcmToken = await TryGetFcmTokenAsync();
        if (string.IsNullOrWhiteSpace(fcmToken) || string.IsNullOrWhiteSpace(jwtToken))
            return;

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/device-token")
        {
            Content = JsonContent.Create(new { Token = fcmToken, Platform = "Android" })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);

        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            System.Diagnostics.Debug.WriteLine($"[DeviceToken] Register failed: {(int)response.StatusCode} {response.ReasonPhrase}");
        }
    }

    public async Task UnregisterCurrentTokenAsync(string jwtToken)
    {
        var fcmToken = await TryGetFcmTokenAsync();
        if (string.IsNullOrWhiteSpace(fcmToken) || string.IsNullOrWhiteSpace(jwtToken))
            return;

        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/device-token")
        {
            Content = JsonContent.Create(new { Token = fcmToken })
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);
        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            System.Diagnostics.Debug.WriteLine($"[DeviceToken] Unregister failed: {(int)response.StatusCode} {response.ReasonPhrase}");
        }
    }

    private static async Task<string?> TryGetFcmTokenAsync()
    {
#if ANDROID
        try
        {
            if (!Plugin.Firebase.CloudMessaging.CrossFirebaseCloudMessaging.IsSupported)
                return null;
            return await Plugin.Firebase.CloudMessaging.CrossFirebaseCloudMessaging.Current.GetTokenAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DeviceToken] FCM token unavailable: {ex.Message}");
            return null;
        }
#else
        return await Task.FromResult<string?>(null);
#endif
    }
}
