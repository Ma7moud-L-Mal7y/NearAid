using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;

namespace NearAid.ViewModels;

/// <summary>
/// Shows the requester the live status of their alert:
///   Searching → Notified → Accepted → En Route → Arrived → Closed
/// The real SignalR events will drive these transitions in M2/M3.
/// </summary>
public partial class RequesterStatusViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public RequesterStatusViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        // Default state: searching for a nearby medic.
        _statusText = AppResources.Status_Searching;
        _statusDetail = AppResources.Status_SearchingDetail;
    }

    [ObservableProperty]
    private string _statusText;

    [ObservableProperty]
    private string _statusDetail;

    // True while searching or while medics have been notified but none accepted yet.
    [ObservableProperty]
    private bool _isWaiting = true;

    // True once a medic accepts and is on the way.
    [ObservableProperty]
    private bool _isMedicOnWay;

    // True once the medic has arrived on scene.
    [ObservableProperty]
    private bool _hasArrived;

    // --- SignalR will call these in later milestones ---

    public void OnMedicAccepted(string medicName)
    {
        IsWaiting = false;
        IsMedicOnWay = true;
        StatusText = AppResources.Status_Accepted;
        StatusDetail = string.Format(AppResources.Status_AcceptedDetail, medicName);
    }

    public void OnMedicEnRoute(string medicName)
    {
        StatusText = AppResources.Status_EnRoute;
        StatusDetail = string.Format(AppResources.Status_EnRouteDetail, medicName);
    }

    public void OnMedicArrived()
    {
        IsMedicOnWay = false;
        HasArrived = true;
        StatusText = AppResources.Status_Arrived;
        StatusDetail = AppResources.Status_ArrivedDetail;
    }

    [RelayCommand]
    private void CallAmbulance()
    {
        // TODO: open the dialer with the local emergency number.
    }

    [RelayCommand]
    private async Task CancelAlert()
    {
        // TODO: tell the server the requester cancelled.
        await _navigation.GoToAsync($"//{Routes.Help}");
    }

    [RelayCommand]
    private async Task ReportFalseAlarm()
    {
        // TODO: tell the server this was a false alarm.
        await _navigation.GoToAsync($"//{Routes.Help}");
    }
}
