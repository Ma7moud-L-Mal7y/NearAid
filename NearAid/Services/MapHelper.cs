using Mapsui;
using Mapsui.Layers;
using Mapsui.Nts;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling;
using Mapsui.UI.Maui;
using NetTopologySuite.Geometries;

namespace NearAid.Services;

/// <summary>
/// Configures a Mapsui MapControl with OpenStreetMap tiles, pin markers, and in-app route polylines.
/// </summary>
public static class MapHelper
{
    private const string RouteLayerName = "RouteLayer";
    private const string MedicPinLayerName = "MedicPin";
    private const string IncidentPinLayerName = "IncidentPin";

    public static MapControl CreateOsmMap(double defaultLat = 30.0444, double defaultLon = 31.2357)
    {
        var mapControl = new MapControl();
        InitializeOsmMap(mapControl, defaultLat, defaultLon);
        return mapControl;
    }

    public static void InitializeOsmMap(MapControl mapControl, double defaultLat = 30.0444, double defaultLon = 31.2357)
    {
        var map = mapControl.Map;
        if (map.Layers.Count == 0)
        {
            map.Layers.Add(OpenStreetMap.CreateTileLayer(userAgent: "NearAid/1.0 (https://github.com/NearAid)"));
        }

        CenterOn(mapControl, defaultLat, defaultLon, resolutionIndex: 14);
    }

    public static void ShowPin(MapControl mapControl, double lat, double lon)
    {
        var map = mapControl.Map;
        RemoveLayer(map, IncidentPinLayerName);

        map.Layers.Add(CreatePinLayer(
            IncidentPinLayerName,
            lat,
            lon,
            Mapsui.Styles.Color.FromArgb(255, 217, 69, 80),
            scale: 0.8));

        CenterOn(mapControl, lat, lon, resolutionIndex: 15);
        mapControl.Refresh();
    }

    /// <summary>
    /// Renders the medic's position, the requester's incident pin, and the route polyline
    /// directly inside the embedded Mapsui map, zooming to fit the full route.
    /// </summary>
    public static void ShowRoute(
        MapControl mapControl,
        double medicLat,
        double medicLon,
        double requesterLat,
        double requesterLon,
        IReadOnlyList<(double Latitude, double Longitude)> routeCoordinates,
        bool isFallback = false)
    {
        var map = mapControl.Map;
        RemoveLayer(map, RouteLayerName);
        RemoveLayer(map, MedicPinLayerName);
        RemoveLayer(map, IncidentPinLayerName);

        var points = routeCoordinates.Count >= 2
            ? routeCoordinates
            : [(medicLat, medicLon), (requesterLat, requesterLon)];

        var mercatorCoords = new Coordinate[points.Count];
        var minX = double.MaxValue;
        var minY = double.MaxValue;
        var maxX = double.MinValue;
        var maxY = double.MinValue;

        for (var i = 0; i < points.Count; i++)
        {
            var (x, y) = SphericalMercator.FromLonLat(points[i].Longitude, points[i].Latitude);
            mercatorCoords[i] = new Coordinate(x, y);
            if (x < minX) minX = x;
            if (y < minY) minY = y;
            if (x > maxX) maxX = x;
            if (y > maxY) maxY = y;
        }

        // Include both endpoints in bounds calculation
        foreach (var (lat, lon) in new[] { (medicLat, medicLon), (requesterLat, requesterLon) })
        {
            var (x, y) = SphericalMercator.FromLonLat(lon, lat);
            if (x < minX) minX = x;
            if (y < minY) minY = y;
            if (x > maxX) maxX = x;
            if (y > maxY) maxY = y;
        }

        var lineFeature = new GeometryFeature(new LineString(mercatorCoords));
        var routeLayer = new MemoryLayer
        {
            Name = RouteLayerName,
            Features = [lineFeature],
            Style = new VectorStyle
            {
                Line = new Pen(Mapsui.Styles.Color.FromArgb(255, 37, 99, 235), 5)
                {
                    PenStyle = isFallback ? PenStyle.Dash : PenStyle.Solid
                }
            }
        };

        map.Layers.Add(routeLayer);
        map.Layers.Add(CreatePinLayer(
            MedicPinLayerName,
            medicLat,
            medicLon,
            Mapsui.Styles.Color.FromArgb(255, 37, 99, 235),
            scale: 0.75));
        map.Layers.Add(CreatePinLayer(
            IncidentPinLayerName,
            requesterLat,
            requesterLon,
            Mapsui.Styles.Color.FromArgb(255, 217, 69, 80),
            scale: 0.85));

        var spanX = Math.Max(maxX - minX, 300);
        var spanY = Math.Max(maxY - minY, 300);
        var padX = spanX * 0.25;
        var padY = spanY * 0.25;
        var bbox = new MRect(minX - padX, minY - padY, maxX + padX, maxY + padY);

        mapControl.Map.Navigator.ZoomToBox(bbox, MBoxFit.Fit);
        mapControl.Refresh();
    }

    private static MemoryLayer CreatePinLayer(string name, double lat, double lon, Mapsui.Styles.Color fillColor, double scale)
    {
        var (x, y) = SphericalMercator.FromLonLat(lon, lat);
        var feature = new GeometryFeature(new NetTopologySuite.Geometries.Point(x, y));

        return new MemoryLayer
        {
            Name = name,
            Features = [feature],
            Style = new SymbolStyle
            {
                SymbolScale = scale,
                Fill = new Mapsui.Styles.Brush(fillColor),
                Outline = new Pen(Mapsui.Styles.Color.White, 2)
            }
        };
    }

    private static void RemoveLayer(Mapsui.Map map, string layerName)
    {
        var existing = map.Layers.FirstOrDefault(l => l.Name == layerName);
        if (existing is not null)
            map.Layers.Remove(existing);
    }

    private static void CenterOn(MapControl mapControl, double lat, double lon, int resolutionIndex)
    {
        var (x, y) = SphericalMercator.FromLonLat(lon, lat);
        var center = new MPoint(x, y);
        var resolutions = mapControl.Map.Navigator.Resolutions;
        var res = resolutionIndex < resolutions.Count
            ? resolutions[resolutionIndex]
            : resolutions.LastOrDefault();

        mapControl.Map.Navigator.CenterOnAndZoomTo(center, res);
    }
}
