using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;

namespace NearAid.ViewModels;

/// <summary>
/// After the medic accepts an alert, this page shows the route to the requester
/// and lets the medic mark progress: En Route → Arrived → Close.
/// SignalR will broadcast these transitions in M2/M3.
/// </summary>
public partial class MedicStatusViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public MedicStatusViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        _statusText = AppResources.MedicStatus_Accepted;
        _distanceText = string.Empty;
    }

    [ObservableProperty]
    private string _statusText;

    [ObservableProperty]
    private string _distanceText;

    [ObservableProperty]
    private bool _isEnRoute;

    [ObservableProperty]
    private bool _hasArrived;

    [RelayCommand]
    private void MarkEnRoute()
    {
        IsEnRoute = true;
        StatusText = AppResources.Status_EnRoute;
        // TODO: notify the server via SignalR.
    }

    [RelayCommand]
    private void MarkArrived()
    {
        IsEnRoute = false;
        HasArrived = true;
        StatusText = AppResources.Status_Arrived;
        // TODO: notify the server via SignalR.
    }

    [RelayCommand]
    private async Task CloseAlert()
    {
        // TODO: tell the server the alert is closed.
        await _navigation.GoToAsync($"//{Routes.MedicView}");
    }
}
