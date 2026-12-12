using Mapsui.UI.Maui;
using NearAid.Services;
using NearAid.ViewModels;

namespace NearAid.Views;

public partial class RequesterStatusPage : ContentPage
{
    private readonly MapControl _liveMap;

    public RequesterStatusPage(RequesterStatusViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        _liveMap = MapHelper.CreateOsmMap();
        MapHost.Content = _liveMap;

        viewModel.MapCoordinatesUpdated += (lat, lon) =>
            MainThread.BeginInvokeOnMainThread(() => MapHelper.ShowPin(_liveMap, lat, lon));

        if (viewModel.MapLat.HasValue && viewModel.MapLon.HasValue)
            MapHelper.ShowPin(_liveMap, viewModel.MapLat.Value, viewModel.MapLon.Value);
    }
}
