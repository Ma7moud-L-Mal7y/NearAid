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
/// Configures a Mapsui MapControl with OpenStreetMap tiles and an optional pin marker.
/// </summary>
public static class MapHelper
{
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
        const string pinLayerName = "IncidentPin";

        var existing = map.Layers.FirstOrDefault(l => l.Name == pinLayerName);
        if (existing is not null)
            map.Layers.Remove(existing);

        var (x, y) = SphericalMercator.FromLonLat(lon, lat);
        var feature = new GeometryFeature(new NetTopologySuite.Geometries.Point(x, y));

        var pinLayer = new MemoryLayer
        {
            Name = pinLayerName,
            Features = [feature],
            Style = new SymbolStyle
            {
                SymbolScale = 0.8,
                Fill = new Mapsui.Styles.Brush(Mapsui.Styles.Color.FromArgb(255, 217, 69, 80)),
                Outline = new Pen(Mapsui.Styles.Color.White, 2)
            }
        };

        map.Layers.Add(pinLayer);
        CenterOn(mapControl, lat, lon, resolutionIndex: 15);
        mapControl.Refresh();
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
