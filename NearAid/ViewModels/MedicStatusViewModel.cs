using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;
using NearAid.Shared.Enums;
using NearAid.Shared.Services;

namespace NearAid.ViewModels;

public sealed record RouteOverlay(
    double MedicLat,
    double MedicLon,
    double RequesterLat,
    double RequesterLon,
    IReadOnlyList<(double Latitude, double Longitude)> Coordinates,
    bool IsFallback);

[QueryProperty(nameof(AlertIdText), "alertId")]
public partial class MedicStatusViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly ISignalRService _signalR;
    private readonly ISessionService _session;
    private readonly IAlertService _alerts;
    private readonly IDialogService _dialogs;
    private readonly IAlertTimingService? _timing;
    private readonly ILocationService? _location;
    private readonly IRoutingService? _routing;
    private CancellationTokenSource? _routeCts;

    public MedicStatusViewModel(
        INavigationService navigation,
        ISignalRService signalR,
        ISessionService session,
        IAlertService alerts,
        IDialogService dialogs,
        IAlertTimingService? timing = null,
        ILocationService? location = null,
        IRoutingService? routing = null)
    {
        _navigation = navigation;
        _signalR = signalR;
        _session = session;
        _alerts = alerts;
        _dialogs = dialogs;
        _timing = timing;
        _location = location;
        _routing = routing;
        _statusText = AppResources.MedicStatus_Accepted;
        _distanceText = AppResources.MedicStatus_LocationPlaceholder;
        _alerts.AlertChanged += OnAlertChanged;
    }

    public int AlertId { get; private set; }
    public string AlertIdText
    {
        get => AlertId.ToString();
        set { if (int.TryParse(value, out var id)) { AlertId = id; _ = RefreshAsync(); } }
    }

    [ObservableProperty] private string _statusText;
    [ObservableProperty] private string _distanceText;
    [ObservableProperty] private bool _isEnRoute;
    [ObservableProperty] private bool _hasArrived;
    public bool CanMarkEnRoute => !IsEnRoute && !HasArrived;
    partial void OnIsEnRouteChanged(bool value) => OnPropertyChanged(nameof(CanMarkEnRoute));
    partial void OnHasArrivedChanged(bool value) => OnPropertyChanged(nameof(CanMarkEnRoute));
    [ObservableProperty] private string _actionMessage = string.Empty;
    [ObservableProperty] private double? _mapLat;
    [ObservableProperty] private double? _mapLon;
    [ObservableProperty] private bool _isWalkingMode;
    public bool IsDrivingMode => !IsWalkingMode;
    partial void OnIsWalkingModeChanged(bool value) => OnPropertyChanged(nameof(IsDrivingMode));

    public RouteOverlay? CurrentRoute { get; private set; }
    public event Action<double, double>? MapCoordinatesUpdated;
    public event Action<RouteOverlay>? RouteUpdated;

    public bool HasActionMessage => !string.IsNullOrWhiteSpace(ActionMessage);
    partial void OnActionMessageChanged(string value) => OnPropertyChanged(nameof(HasActionMessage));

    private async Task RefreshAsync()
    {
        if (AlertId <= 0) return;
        var alert = await _alerts.GetAlertAsync(AlertId);
        if (alert is not null)
        {
            Apply(alert.Status);
            if (alert.RequesterLat.HasValue && alert.RequesterLon.HasValue)
            {
                ApplyRequesterCoordinates(alert.RequesterLat.Value, alert.RequesterLon.Value);
                await UpdateRouteAsync();
            }
        }
    }

    private void OnAlertChanged(Shared.DTOs.AlertResponse alert)
    {
        if (alert.AlertId != AlertId) return;
        RunOnMain(() =>
        {
            Apply(alert.Status);
            if (alert.RequesterLat.HasValue && alert.RequesterLon.HasValue)
            {
                ApplyRequesterCoordinates(alert.RequesterLat.Value, alert.RequesterLon.Value);
                _ = UpdateRouteAsync();
            }
        });
    }

    private void ApplyRequesterCoordinates(double lat, double lon)
    {
        MapLat = lat;
        MapLon = lon;
        if (CurrentRoute is null)
        {
            DistanceText = $"Requester: {lat:F5}, {lon:F5}";
            MapCoordinatesUpdated?.Invoke(lat, lon);
        }
    }

    private async Task UpdateRouteAsync()
    {
        if (!MapLat.HasValue || !MapLon.HasValue)
            return;

        if (_location is null || _routing is null)
        {
            MapCoordinatesUpdated?.Invoke(MapLat.Value, MapLon.Value);
            return;
        }

        _routeCts?.Cancel();
        _routeCts?.Dispose();
        _routeCts = new CancellationTokenSource();
        var ct = _routeCts.Token;

        try
        {
            var hasPermission = await _location.HasLocationPermissionAsync();
            if (!hasPermission)
                hasPermission = await _location.RequestLocationPermissionAsync();

            var medicPos = hasPermission ? await _location.GetCurrentLocationAsync() : null;
            if (ct.IsCancellationRequested) return;

            if (medicPos is null)
            {
                DistanceText = $"Requester: {MapLat.Value:F5}, {MapLon.Value:F5}";
                MapCoordinatesUpdated?.Invoke(MapLat.Value, MapLon.Value);
                return;
            }

            var route = await _routing.GetRouteAsync(
                medicPos.Value.Latitude,
                medicPos.Value.Longitude,
                MapLat.Value,
                MapLon.Value,
                IsWalkingMode,
                ct);

            if (ct.IsCancellationRequested) return;

            var overlay = new RouteOverlay(
                medicPos.Value.Latitude,
                medicPos.Value.Longitude,
                MapLat.Value,
                MapLon.Value,
                route.Coordinates,
                route.IsFallback);

            RunOnMain(() =>
            {
                CurrentRoute = overlay;
                DistanceText = FormatRouteSummary(route.DistanceMeters, route.DurationSeconds, IsWalkingMode);
                RouteUpdated?.Invoke(overlay);
            });
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer route request
        }
    }

    private static string FormatRouteSummary(double distanceMeters, double durationSeconds, bool isWalking)
    {
        var distLabel = distanceMeters < 1000
            ? $"{Math.Round(distanceMeters):F0} m"
            : $"{distanceMeters / 1000.0:F1} km";
        var mins = Math.Max(1, (int)Math.Round(durationSeconds / 60.0));
        var modeLabel = isWalking ? AppResources.MedicStatus_Walk : AppResources.MedicStatus_Drive;
        return $"{distLabel} • ~{mins} min ({modeLabel})";
    }

    private void Apply(AlertStatus status)
    {
        switch (status)
        {
            case AlertStatus.Accepted:
                IsEnRoute = false; HasArrived = false; StatusText = AppResources.MedicStatus_Accepted; break;
            case AlertStatus.EnRoute:
                IsEnRoute = true; HasArrived = false; StatusText = AppResources.Status_EnRoute; break;
            case AlertStatus.Arrived:
                IsEnRoute = false; HasArrived = true; StatusText = AppResources.Status_Arrived; break;
            case AlertStatus.Closed:
            case AlertStatus.Cancelled:
            case AlertStatus.FalseAlarm:
                ActionMessage = status == AlertStatus.Cancelled ? AppResources.Medic_AlertCancelled : AppResources.Medic_AlertNoLongerActive;
                break;
        }
    }

    [RelayCommand]
    private void SelectWalkMode()
    {
        IsWalkingMode = true;
        _ = UpdateRouteAsync();
    }

    [RelayCommand]
    private void SelectDriveMode()
    {
        IsWalkingMode = false;
        _ = UpdateRouteAsync();
    }

    [RelayCommand]
    private async Task RefreshRoute()
    {
        if (!MapLat.HasValue || !MapLon.HasValue)
        {
            ActionMessage = AppResources.MedicStatus_LocationUnavailable;
            return;
        }

        await UpdateRouteAsync();
    }

    [RelayCommand]
    private async Task OpenInMaps()
    {
        if (!MapLat.HasValue || !MapLon.HasValue)
        {
            ActionMessage = AppResources.MedicStatus_LocationUnavailable;
            return;
        }

        var mode = IsWalkingMode ? NavigationMode.Walking : NavigationMode.Driving;
        try
        {
            await Microsoft.Maui.ApplicationModel.Map.Default.OpenAsync(
                MapLat.Value,
                MapLon.Value,
                new MapLaunchOptions
                {
                    Name = AppResources.MedicStatus_Title,
                    NavigationMode = mode
                });
        }
        catch
        {
            ActionMessage = AppResources.MedicStatus_MapLaunchFailed;
        }
    }

    [RelayCommand]
    private async Task MarkEnRoute()
    {
        if (AlertId <= 0) return;
        await _alerts.MarkEnRouteAsync(AlertId);
        _timing?.Record(AlertId, "Medic", "status_enroute");
        IsEnRoute = true; HasArrived = false; StatusText = AppResources.Status_EnRoute;
        ActionMessage = AppResources.MedicStatus_EnRouteConfirmed;
        FeedbackService.MedicAction();
        if (_signalR.IsConnected) await _signalR.UpdateAlertStatusAsync(AlertId.ToString(), "EnRoute", _session.UserName);
    }

    [RelayCommand]
    private async Task MarkArrived()
    {
        if (AlertId <= 0) return;
        await _alerts.MarkArrivedAsync(AlertId);
        _timing?.Record(AlertId, "Medic", "status_arrived");
        IsEnRoute = false; HasArrived = true; StatusText = AppResources.Status_Arrived;
        ActionMessage = AppResources.MedicStatus_ArrivedConfirmed;
        FeedbackService.MedicAction();
        if (_signalR.IsConnected) await _signalR.UpdateAlertStatusAsync(AlertId.ToString(), "Arrived", _session.UserName);
    }

    [RelayCommand]
    private async Task CloseAlert()
    {
        if (AlertId <= 0) return;
        await _alerts.CompleteAsync(AlertId);
        _timing?.Record(AlertId, "Medic", "status_closed");
        FeedbackService.MedicAction();
        if (_signalR.IsConnected)
        {
            await _signalR.UpdateAlertStatusAsync(AlertId.ToString(), "Closed", _session.UserName);
            await _signalR.LeaveAlertAsync(AlertId.ToString());
        }
        await _navigation.GoToAsync($"//{Routes.MedicView}");
    }

    [RelayCommand]
    private async Task CancelWithoutPenalty()
    {
        if (AlertId <= 0) { await _navigation.GoToAsync($"//{Routes.MedicView}"); return; }
        var confirm = await _dialogs.ConfirmAsync(AppResources.MedicStatus_CancelTitle, AppResources.MedicStatus_CancelBody, AppResources.MedicStatus_CancelConfirm, AppResources.Status_NoKeep);
        if (!confirm) return;
        await _alerts.CancelAsync(AlertId, "Cancelled by medic (no penalty)");
        if (_signalR.IsConnected) await _signalR.LeaveAlertAsync(AlertId.ToString());
        await _navigation.GoToAsync($"//{Routes.MedicView}");
    }

    private static void RunOnMain(Action action)
    {
        try { if (MainThread.IsMainThread) { action(); return; } MainThread.BeginInvokeOnMainThread(action); }
        catch { action(); }
    }
}
