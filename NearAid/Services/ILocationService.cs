namespace NearAid.Services;

/// <summary>
/// Requests runtime location permissions and returns the device's current GPS position.
/// Used by the hourly check-in to send the medic's location to the availability endpoint.
/// </summary>
public interface ILocationService
{
    /// <summary>
    /// Whether <c>ACCESS_FINE_LOCATION</c> has been granted.
    /// </summary>
    Task<bool> HasLocationPermissionAsync();

    /// <summary>
    /// Request <c>ACCESS_FINE_LOCATION</c> (and <c>ACCESS_COARSE_LOCATION</c>) at runtime.
    /// Returns true if the user grants the permission.
    /// </summary>
    Task<bool> RequestLocationPermissionAsync();

    /// <summary>
    /// Get the device's current latitude/longitude.
    /// Returns null if the location is unavailable or permission was denied.
    /// </summary>
    Task<(double Latitude, double Longitude)?> GetCurrentLocationAsync();
}
