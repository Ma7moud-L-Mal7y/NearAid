namespace NearAid.Services;

/// <summary>
/// Uses MAUI's built-in <see cref="Permissions"/> and <see cref="Geolocation"/> APIs
/// to request runtime location access and fetch the current GPS fix.
/// These APIs delegate to the Android location provider under the hood.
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

            var request = new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(15));
            var location = await Geolocation.Default.GetLocationAsync(request);

            if (location is not null)
                return (location.Latitude, location.Longitude);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NearAid.Location] Error: {ex.Message}");
        }

        return null;
    }
}
