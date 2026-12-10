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
    private readonly ISignalRService _signalR;
    private readonly ISessionService _session;

    public string AlertId { get; set; } = "demo-alert";

    public MedicStatusViewModel(
        INavigationService navigation,
        ISignalRService signalR,
        ISessionService session)
    {
        _navigation = navigation;
        _signalR = signalR;
        _session = session;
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
    private async Task MarkEnRoute()
    {
        IsEnRoute = true;
        StatusText = AppResources.Status_EnRoute;
        if (_signalR.IsConnected)
            await _signalR.UpdateAlertStatusAsync(AlertId, "EnRoute", _session.UserName);
    }

    [RelayCommand]
    private async Task MarkArrived()
    {
        IsEnRoute = false;
        HasArrived = true;
        StatusText = AppResources.Status_Arrived;
        if (_signalR.IsConnected)
            await _signalR.UpdateAlertStatusAsync(AlertId, "Arrived", _session.UserName);
    }

    [RelayCommand]
    private async Task CloseAlert()
    {
        if (_signalR.IsConnected)
        {
            await _signalR.UpdateAlertStatusAsync(AlertId, "Closed", _session.UserName);
            await _signalR.LeaveAlertAsync(AlertId);
        }
        await _navigation.GoToAsync($"//{Routes.MedicView}");
    }
}
