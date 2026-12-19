namespace NearAid.Services;

/// <summary>
/// Uses MAUI's built-in <see cref="Permissions"/> and <see cref="Geolocation"/> APIs
/// to request runtime location access and fetch the current GPS fix quickly.
/// </summary>
public class LocationService : ILocationService
{
    private static readonly TimeSpan FreshCachedMaxAge = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan FallbackCachedMaxAge = TimeSpan.FromMinutes(2);
    private const double PreciseAccuracyMeters = 25.0;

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

            var now = DateTimeOffset.UtcNow;
            var lastKnown = await Geolocation.Default.GetLastKnownLocationAsync();

            // Only reuse a cached fix if it is both very recent and already GPS-precise.
            // Coarse network/cell-tower cached fixes (100-500m) must not bypass a fresh GPS fix.
            if (lastKnown is not null
                && now - lastKnown.Timestamp < FreshCachedMaxAge
                && lastKnown.Accuracy is > 0 and <= PreciseAccuracyMeters)
            {
                return (lastKnown.Latitude, lastKnown.Longitude);
            }

            // Request full-accuracy GPS fix first.
            var bestRequest = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10))
            {
                RequestFullAccuracy = true
            };
            var location = await Geolocation.Default.GetLocationAsync(bestRequest);

            // Fall back to High accuracy if Best times out (e.g. indoors).
            if (location is null)
            {
                var highRequest = new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(6))
                {
                    RequestFullAccuracy = true
                };
                location = await Geolocation.Default.GetLocationAsync(highRequest);
            }

            if (location is not null)
            {
                // If a recent cached GPS fix is strictly more accurate than the returned fix, prefer it.
                if (lastKnown is not null
                    && now - lastKnown.Timestamp < FallbackCachedMaxAge
                    && lastKnown.Accuracy is > 0
                    && (!location.Accuracy.HasValue || lastKnown.Accuracy.Value < location.Accuracy.Value))
                {
                    return (lastKnown.Latitude, lastKnown.Longitude);
                }

                return (location.Latitude, location.Longitude);
            }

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
