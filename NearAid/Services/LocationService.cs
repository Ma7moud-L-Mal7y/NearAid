namespace NearAid.Services;

/// <summary>
/// Uses MAUI's built-in <see cref="Permissions"/> and <see cref="Geolocation"/> APIs
/// to request runtime location access and fetch the current GPS fix quickly.
/// </summary>
public class LocationService : ILocationService
{
    public async Task<bool> HasLocationPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        return status == PermissionStatus.Granted;
    }

    public async Task<bool> RequestLocationPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status == PermissionStatus.Granted)
            return true;

        status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        return status == PermissionStatus.Granted;
    }

    public async Task<(double Latitude, double Longitude)?> GetCurrentLocationAsync()
    {
        try
        {
            var hasPermission = await HasLocationPermissionAsync();
            if (!hasPermission)
                return null;

            // Use a recent cached fix first so UI/requests don't stall 15s indoors waiting for GPS.
            var lastKnown = await Geolocation.Default.GetLastKnownLocationAsync();
            if (lastKnown is not null && DateTimeOffset.UtcNow - lastKnown.Timestamp < TimeSpan.FromMinutes(5))
                return (lastKnown.Latitude, lastKnown.Longitude);

            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(5));
            var location = await Geolocation.Default.GetLocationAsync(request);

            if (location is not null)
                return (location.Latitude, location.Longitude);

            if (lastKnown is not null)
                return (lastKnown.Latitude, lastKnown.Longitude);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NearAid.Location] Error: {ex.Message}");
        }

        return null;
    }
}
