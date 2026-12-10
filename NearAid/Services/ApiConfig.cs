namespace NearAid.Services;

/// <summary>
/// Central place for API base URL configuration.
/// Switch <see cref="UsePhysicalDevice"/> to target a real phone on your LAN.
/// Ports must match NearAid.Api/Properties/launchSettings.json (http: 5187, https: 7188).
/// </summary>
public static class ApiConfig
{
    // Set to true when testing on a physical Android device on the same network as the API host.
    // Set to false when testing on the Android emulator (10.0.2.2 maps to host localhost).
    public const bool UsePhysicalDevice = false;

    // LAN IP of the machine running NearAid.Api (used only when UsePhysicalDevice is true).
    public const string PhysicalDeviceHost = "192.168.1.100";

    // Match launchSettings.json http profile.
    public const int HttpPort = 5187;
    public const int HttpsPort = 7188;

    // Milestone 3: single switch for alert flow. True = in-app mock (no backend needed).
    public static bool UseMockAlerts { get; set; } =
#if DEBUG
        true;
#else
        false;
#endif

    // Emergency number shown in requester flow (configurable by country; default Egypt).
    public static string EmergencyNumber { get; set; } = "123";

#if DEBUG
    // Debug uses HTTP to avoid dev-cert trust issues on emulator/device; cleartext is allowed in Debug manifest only.
    public const bool UseHttps = false;
#else
    public const bool UseHttps = true;
#endif

    public static string BaseUrl
    {
        get
        {
            var scheme = UseHttps ? "https" : "http";
            var port = UseHttps ? HttpsPort : HttpPort;
            var host = UsePhysicalDevice ? PhysicalDeviceHost : EmulatorHost;
            return $"{scheme}://{host}:{port}";
        }
    }

    private static string EmulatorHost =>
#if ANDROID
        "10.0.2.2";
#else
        "localhost";
#endif

    public static string AlertHubUrl => $"{BaseUrl}/hubs/alert";
}
