namespace NearAid.Api.Services;

/// <summary>
/// Geospatial and time-window math helpers for Haversine distance and hourly availability.
/// </summary>
public static class GeoMath
{
    private const double EarthRadiusMeters = 6_371_000.0;

    /// <summary>
    /// Computes the great-circle Haversine distance in meters between two WGS84 coordinates.
    /// </summary>
    public static double HaversineMeters(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EarthRadiusMeters * c;
    }

    /// <summary>
    /// Returns the end of the current UTC hour (used for "available for current hour only").
    /// </summary>
    public static DateTime EndOfCurrentHourUtc(DateTime utcNow) =>
        new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, utcNow.Hour, 0, 0, DateTimeKind.Utc).AddHours(1);

    private static double ToRadians(double degrees) => degrees * (Math.PI / 180.0);
}
