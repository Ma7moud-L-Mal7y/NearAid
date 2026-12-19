namespace NearAid.Services;

/// <summary>
/// Central place for API base URL configuration.
/// Switch <see cref="UsePhysicalDevice"/> to target a real phone on your LAN.
/// Ports must match NearAid.Api/Properties/launchSettings.json (http: 5187, https: 7188).
/// </summary>
public static class ApiConfig
{
    private const string ServerUrlPreferenceKey = "api_base_url";

    // Optional: set this to your deployed cloud or static tunnel URL (e.g. "https://api.nearaid.com")
    // to bake it into builds without needing any runtime configuration.
    public const string? PublicBaseUrl = "https://beside-stream-harley-utilities.trycloudflare.com";

    // Set to true when testing on a physical Android device on the same network as the API host.
    // Set to false when testing on the Android emulator (10.0.2.2 maps to host localhost).
    public const bool UsePhysicalDevice = true;

    // LAN IP of the machine running NearAid.Api (used only when UsePhysicalDevice is true).
    public const string PhysicalDeviceHost = "127.0.0.1";

    // Match launchSettings.json http profile.
    public const int HttpPort = 5187;
    public const int HttpsPort = 7188;

    // Milestone 3: single switch for alert flow. True = in-app mock (no backend needed).
    public static bool UseMockAlerts { get; set; } = false;

    // Emergency number shown in requester flow (configurable by country; default Egypt).
    public static string EmergencyNumber { get; set; } = "123";

#if DEBUG
    // Debug uses HTTP to avoid dev-cert trust issues on emulator/device; cleartext is allowed in Debug manifest only.
    public const bool UseHttps = false;
#else
    public const bool UseHttps = true;
#endif

    /// <summary>
    /// Optional runtime override (e.g. a Cloudflare/ngrok/Dev Tunnel URL) persisted in Preferences.
    /// Set to null or empty to fall back to <see cref="PublicBaseUrl"/> or the local host.
    /// </summary>
    public static string? CustomBaseUrl
    {
        get
        {
            var saved = Preferences.Default.Get(ServerUrlPreferenceKey, string.Empty);
            return TryNormalizeBaseUrl(saved, out var normalized) && !string.IsNullOrEmpty(normalized)
                ? normalized
                : null;
        }
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                Preferences.Default.Remove(ServerUrlPreferenceKey);
                return;
            }

            if (!TryNormalizeBaseUrl(value, out var normalized) || string.IsNullOrEmpty(normalized))
                throw new ArgumentException("Invalid server URL. Use http:// or https://.", nameof(value));

            Preferences.Default.Set(ServerUrlPreferenceKey, normalized);
        }
    }

    public static string DefaultBaseUrl
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(PublicBaseUrl) &&
                TryNormalizeBaseUrl(PublicBaseUrl, out var publicUrl) &&
                !string.IsNullOrEmpty(publicUrl))
            {
                return publicUrl;
            }

            var scheme = UseHttps ? "https" : "http";
            var port = UseHttps ? HttpsPort : HttpPort;
            var host = UsePhysicalDevice ? PhysicalDeviceHost : EmulatorHost;
            return $"{scheme}://{host}:{port}";
        }
    }

    public static string BaseUrl => CustomBaseUrl ?? DefaultBaseUrl;

    public static bool TryNormalizeBaseUrl(string? rawUrl, out string normalizedUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            normalizedUrl = string.Empty;
            return true;
        }

        var trimmed = rawUrl.Trim().TrimEnd('/');
        if (!trimmed.Contains("://", StringComparison.Ordinal))
            trimmed = $"https://{trimmed}";

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
            !string.IsNullOrWhiteSpace(uri.Host))
        {
            normalizedUrl = trimmed;
            return true;
        }

        normalizedUrl = string.Empty;
        return false;
    }

    private static string EmulatorHost =>
#if ANDROID
        "10.0.2.2";
#else
        "localhost";
#endif

    public static string AlertHubUrl => $"{BaseUrl}/hubs/alert";
}
