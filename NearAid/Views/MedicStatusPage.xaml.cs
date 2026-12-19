using Mapsui.UI.Maui;
using NearAid.Services;
using NearAid.ViewModels;

namespace NearAid.Views;

public partial class MedicStatusPage : ContentPage
{
    private readonly MapControl _liveMap;

    public MedicStatusPage(MedicStatusViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        _liveMap = MapHelper.CreateOsmMap();
        MapHost.Content = _liveMap;

        viewModel.MapCoordinatesUpdated += (lat, lon) =>
            MainThread.BeginInvokeOnMainThread(() => MapHelper.ShowPin(_liveMap, lat, lon));

        viewModel.RouteUpdated += route =>
            MainThread.BeginInvokeOnMainThread(() =>
                MapHelper.ShowRoute(
                    _liveMap,
                    route.MedicLat,
                    route.MedicLon,
                    route.RequesterLat,
                    route.RequesterLon,
                    route.Coordinates,
                    route.IsFallback));

        if (viewModel.CurrentRoute is { } existingRoute)
        {
            MapHelper.ShowRoute(
                _liveMap,
                existingRoute.MedicLat,
                existingRoute.MedicLon,
                existingRoute.RequesterLat,
                existingRoute.RequesterLon,
                existingRoute.Coordinates,
                existingRoute.IsFallback);
        }
        else if (viewModel.MapLat.HasValue && viewModel.MapLon.HasValue)
        {
            MapHelper.ShowPin(_liveMap, viewModel.MapLat.Value, viewModel.MapLon.Value);
        }
    }
}
