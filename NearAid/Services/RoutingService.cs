using System.Globalization;
using System.Text.Json;

namespace NearAid.Services;

/// <summary>
/// Fetches driving or walking routes from OpenStreetMap's OSRM API,
/// with an automatic straight-line Haversine fallback when offline.
/// </summary>
public sealed class RoutingService : IRoutingService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(6)
    };

    public async Task<RouteResult> GetRouteAsync(
        double originLat,
        double originLon,
        double destLat,
        double destLon,
        bool isWalking,
        CancellationToken ct = default)
    {
        var straightLineMeters = HaversineMeters(originLat, originLon, destLat, destLon);
        if (straightLineMeters < 50)
            return CreateFallbackRoute(originLat, originLon, destLat, destLon, isWalking);

        try
        {
            var url = isWalking
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "https://routing.openstreetmap.de/routed-foot/route/v1/foot/{0:F6},{1:F6};{2:F6},{3:F6}?overview=full&geometries=geojson",
                    originLon, originLat, destLon, destLat)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "https://routing.openstreetmap.de/routed-car/route/v1/driving/{0:F6},{1:F6};{2:F6},{3:F6}?overview=full&geometries=geojson",
                    originLon, originLat, destLon, destLat);

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("NearAid/1.0");

            using var response = await Http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
            {
                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

                if (doc.RootElement.TryGetProperty("routes", out var routes) &&
                    routes.ValueKind == JsonValueKind.Array &&
                    routes.GetArrayLength() > 0)
                {
                    var route = routes[0];
                    var distance = route.GetProperty("distance").GetDouble();
                    var duration = route.GetProperty("duration").GetDouble();

                    // Guard against one-way street snap loops when origin and destination are very close.
                    if (straightLineMeters < 250 && distance > straightLineMeters * 4)
                        return CreateFallbackRoute(originLat, originLon, destLat, destLon, isWalking);

                    var coords = new List<(double Latitude, double Longitude)>();
                    var coordArray = route.GetProperty("geometry").GetProperty("coordinates");
                    foreach (var pt in coordArray.EnumerateArray())
                    {
                        if (pt.GetArrayLength() >= 2)
                        {
                            var lon = pt[0].GetDouble();
                            var lat = pt[1].GetDouble();
                            coords.Add((lat, lon));
                        }
                    }

                    if (coords.Count >= 2)
                        return new RouteResult(coords, distance, duration, IsFallback: false);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NearAid.Routing] OSRM fallback: {ex.Message}");
        }

        return CreateFallbackRoute(originLat, originLon, destLat, destLon, isWalking);
    }

    internal static RouteResult CreateFallbackRoute(
        double originLat,
        double originLon,
        double destLat,
        double destLon,
        bool isWalking)
    {
        var distanceMeters = HaversineMeters(originLat, originLon, destLat, destLon);
        var speedMetersPerSecond = isWalking ? 1.35 : 11.1; // ~4.9 km/h walk, ~40 km/h drive
        var durationSeconds = distanceMeters / speedMetersPerSecond;

        return new RouteResult(
            [(originLat, originLon), (destLat, destLon)],
            distanceMeters,
            durationSeconds,
            IsFallback: true);
    }

    internal static double HaversineMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusMeters = 6371000.0;
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return earthRadiusMeters * c;
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);
}
