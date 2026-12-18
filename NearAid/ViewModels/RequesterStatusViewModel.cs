using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;
using NearAid.Shared.Enums;
using NearAid.Shared.Services;

namespace NearAid.ViewModels;

[QueryProperty(nameof(AlertIdText), "alertId")]
public partial class RequesterStatusViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly ISignalRService _signalR;
    private readonly IAlertService _alerts;
    private readonly IDialogService _dialogs;

    public RequesterStatusViewModel(INavigationService navigation, ISignalRService signalR, IAlertService alerts, IDialogService dialogs)
    {
        _navigation = navigation;
        _signalR = signalR;
        _alerts = alerts;
        _dialogs = dialogs;
        _statusText = AppResources.Status_Searching;
        _statusDetail = AppResources.Status_SearchingDetail;
        _statusIcon = "⏳";
        _signalR.OnAlertStatusChanged += HandleAlertStatusChanged;
        _alerts.AlertChanged += HandleAlertChanged;
    }

    public int AlertId { get; private set; }
    public string AlertIdText
    {
        get => AlertId.ToString();
        set { if (int.TryParse(value, out var id)) { AlertId = id; _ = RefreshAsync(); } }
    }

    [ObservableProperty] private string _statusText;
    [ObservableProperty] private string _statusDetail;
    [ObservableProperty] private string _statusIcon;
    [ObservableProperty] private bool _isWaiting = true;
    [ObservableProperty] private bool _isMedicOnWay;
    [ObservableProperty] private bool _hasArrived;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private double? _mapLat;
    [ObservableProperty] private double? _mapLon;

    public event Action<double, double>? MapCoordinatesUpdated;

    public bool CanCancel => IsWaiting && AlertId > 0;
    public bool CanReportFalseAlarm => AlertId > 0 && !HasArrived && StatusText != AppResources.Status_Closed;

    partial void OnIsWaitingChanged(bool value) => OnPropertyChanged(nameof(CanCancel));
    partial void OnHasArrivedChanged(bool value) => OnPropertyChanged(nameof(CanReportFalseAlarm));
    partial void OnStatusTextChanged(string value) => OnPropertyChanged(nameof(CanReportFalseAlarm));

    private async Task RefreshAsync()
    {
        if (AlertId <= 0) return;
        var alert = await _alerts.GetAlertAsync(AlertId);
        if (alert is not null)
        {
            ApplyStatus(alert.Status, alert.AcceptedMedicName);
            UpdateCoordinates(alert.RequesterLat, alert.RequesterLon);
        }
    }

    private void HandleAlertChanged(Shared.DTOs.AlertResponse alert)
    {
        if (alert.AlertId != AlertId) return;
        RunOnMain(() =>
        {
            ApplyStatus(alert.Status, alert.AcceptedMedicName);
            UpdateCoordinates(alert.RequesterLat, alert.RequesterLon);
        });
    }

    private void UpdateCoordinates(double? lat, double? lon)
    {
        if (!lat.HasValue || !lon.HasValue) return;
        MapLat = lat.Value;
        MapLon = lon.Value;
        MapCoordinatesUpdated?.Invoke(lat.Value, lon.Value);
    }

    private void HandleAlertStatusChanged(AlertStatusEvent evt)
    {
        if (!string.Equals(evt.AlertId, AlertId.ToString(), StringComparison.OrdinalIgnoreCase)) return;
        RunOnMain(() =>
        {
            if (Enum.TryParse<AlertStatus>(evt.Status, true, out var status))
                ApplyStatus(status, evt.MedicName);
        });
    }

    private static void RunOnMain(Action action)
    {
        try
        {
            if (MainThread.IsMainThread) { action(); return; }
            MainThread.BeginInvokeOnMainThread(action);
        }
        catch
        {
            action();
        }
    }

    private void ApplyStatus(AlertStatus status, string? medicName)
    {
        var name = string.IsNullOrWhiteSpace(medicName) ? AppResources.Status_MedicDefaultName : medicName;
        switch (status)
        {
            case AlertStatus.Created:
            case AlertStatus.Searching:
                IsWaiting = true; IsMedicOnWay = false; HasArrived = false;
                StatusIcon = "⏳"; StatusText = AppResources.Status_Searching; StatusDetail = AppResources.Status_SearchingDetail; break;
            case AlertStatus.Accepted:
                IsWaiting = false; IsMedicOnWay = true; HasArrived = false;
                StatusIcon = "✅"; StatusText = AppResources.Status_Accepted; StatusDetail = string.Format(AppResources.Status_AcceptedDetail, name);
                FeedbackService.RequesterStatusUpdate(); break;
            case AlertStatus.EnRoute:
                IsWaiting = false; IsMedicOnWay = true; HasArrived = false;
                StatusIcon = "🚑"; StatusText = AppResources.Status_EnRoute; StatusDetail = string.Format(AppResources.Status_EnRouteDetail, name); break;
            case AlertStatus.Arrived:
                IsWaiting = false; IsMedicOnWay = false; HasArrived = true;
                StatusIcon = "📍"; StatusText = AppResources.Status_Arrived; StatusDetail = AppResources.Status_ArrivedDetail;
                FeedbackService.RequesterStatusUpdate(); break;
            case AlertStatus.Closed:
            case AlertStatus.Cancelled:
            case AlertStatus.FalseAlarm:
                IsWaiting = false; IsMedicOnWay = false; HasArrived = false;
                StatusIcon = "ℹ️"; StatusText = AppResources.Status_Closed; StatusDetail = AppResources.Status_ClosedDetail; break;
        }
    }

    [RelayCommand]
    private async Task CallAmbulance()
    {
        try { await Launcher.Default.OpenAsync($"tel:{ApiConfig.EmergencyNumber}"); } catch { }
    }

    [RelayCommand]
    private async Task CancelAlert()
    {
        if (AlertId <= 0) return;
        var confirm = await _dialogs.ConfirmAsync(AppResources.Status_CancelConfirmTitle, AppResources.Status_CancelConfirmBody, AppResources.Status_YesCancel, AppResources.Status_NoKeep);
        if (!confirm) return;
        IsBusy = true;
        try { await _alerts.CancelAsync(AlertId, "Cancelled by requester"); await _navigation.GoToAsync($"//{Routes.Help}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ReportFalseAlarm()
    {
        if (AlertId <= 0) return;
        var confirm = await _dialogs.ConfirmAsync(AppResources.Status_FalseAlarmConfirmTitle, AppResources.Status_FalseAlarmConfirmBody, AppResources.Status_YesReport, AppResources.Status_NoKeep);
        if (!confirm) return;
        IsBusy = true;
        try { await _alerts.ReportFalseAlarmAsync(AlertId, "False alarm reported by requester"); await _navigation.GoToAsync($"//{Routes.Help}"); }
        finally { IsBusy = false; }
    }
}
