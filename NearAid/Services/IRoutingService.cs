namespace NearAid.Services;

public sealed record RouteResult(
    IReadOnlyList<(double Latitude, double Longitude)> Coordinates,
    double DistanceMeters,
    double DurationSeconds,
    bool IsFallback);

/// <summary>
/// Computes a travel route (polyline coordinates, distance, and duration) between two points.
/// </summary>
public interface IRoutingService
{
    Task<RouteResult> GetRouteAsync(
        double originLat,
        double originLon,
        double destLat,
        double destLon,
        bool isWalking,
        CancellationToken ct = default);
}
