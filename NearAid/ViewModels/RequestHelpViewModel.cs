using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;
using NearAid.Shared.Services;

namespace NearAid.ViewModels;

public partial class RequestHelpViewModel : ObservableObject
{
    private const string ConsentKey = "requester_disclaimer_accepted";
    private readonly INavigationService _navigation;
    private readonly IAlertService _alerts;
    private readonly ILocationService _location;

    public RequestHelpViewModel(INavigationService navigation, IAlertService alerts, ILocationService location)
    {
        _navigation = navigation;
        _alerts = alerts;
        _location = location;
        _needsConsent = !Preferences.Default.Get(ConsentKey, false);
    }

    public string CallAmbulanceButtonText => string.Format(AppResources.Request_CallAmbulanceButton, ApiConfig.EmergencyNumber);
    public bool CanRequest => !IsBusy && !NeedsConsent;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _hasActiveAlert;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CanRequest))] private bool _needsConsent;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasStatusMessage))] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _selectedType = "Other";
    [ObservableProperty] private int _activeAlertId;

    public Color BreathingTypeColor => TypeColor("Breathing");
    public Color InjuryTypeColor => TypeColor("Injury");
    public Color UnconsciousTypeColor => TypeColor("Unconscious");
    public Color OtherTypeColor => TypeColor("Other");

    public Color BreathingTextColor => TypeTextColor("Breathing");
    public Color InjuryTextColor => TypeTextColor("Injury");
    public Color UnconsciousTextColor => TypeTextColor("Unconscious");
    public Color OtherTextColor => TypeTextColor("Other");

    public Color BreathingBorderColor => TypeBorderColor("Breathing");
    public Color InjuryBorderColor => TypeBorderColor("Injury");
    public Color UnconsciousBorderColor => TypeBorderColor("Unconscious");
    public Color OtherBorderColor => TypeBorderColor("Other");

    private Color TypeColor(string type) => SelectedType == type
        ? Color.FromArgb("#C81E32")
        : (ThemeService.IsDarkMode ? Color.FromArgb("#162032") : Color.FromArgb("#FFFFFF"));

    private Color TypeTextColor(string type) => SelectedType == type
        ? Colors.White
        : (ThemeService.IsDarkMode ? Color.FromArgb("#F8FAFC") : Color.FromArgb("#0F172A"));

    private Color TypeBorderColor(string type) => SelectedType == type
        ? Color.FromArgb("#9E1424")
        : (ThemeService.IsDarkMode ? Color.FromArgb("#334155") : Color.FromArgb("#CBD5E1"));

    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(CanRequest));
    partial void OnSelectedTypeChanged(string value)
    {
        OnPropertyChanged(nameof(BreathingTypeColor));
        OnPropertyChanged(nameof(InjuryTypeColor));
        OnPropertyChanged(nameof(UnconsciousTypeColor));
        OnPropertyChanged(nameof(OtherTypeColor));
        OnPropertyChanged(nameof(BreathingTextColor));
        OnPropertyChanged(nameof(InjuryTextColor));
        OnPropertyChanged(nameof(UnconsciousTextColor));
        OnPropertyChanged(nameof(OtherTextColor));
        OnPropertyChanged(nameof(BreathingBorderColor));
        OnPropertyChanged(nameof(InjuryBorderColor));
        OnPropertyChanged(nameof(UnconsciousBorderColor));
        OnPropertyChanged(nameof(OtherBorderColor));
    }

    [RelayCommand]
    private Task Close() => _navigation.GoToAsync("..");

    [RelayCommand]
    private async Task CallAmbulance()
    {
        try { await Launcher.Default.OpenAsync($"tel:{ApiConfig.EmergencyNumber}"); }
        catch { StatusMessage = AppResources.Request_CouldNotOpenDialer; }
    }

    [RelayCommand]
    private void AcceptConsent()
    {
        Preferences.Default.Set(ConsentKey, true);
        NeedsConsent = false;
    }

    [RelayCommand]
    private void SelectType(string? type)
    {
        if (!string.IsNullOrWhiteSpace(type)) SelectedType = type;
    }

    [RelayCommand]
    private async Task RequestHelp()
    {
        if (IsBusy || NeedsConsent) return;
        IsBusy = true;
        StatusMessage = AppResources.Request_GettingLocation;
        try
        {
            var granted = await _location.RequestLocationPermissionAsync();
            if (!granted)
            {
                StatusMessage = AppResources.Request_LocationPermissionRequired;
                return;
            }

            var location = await _location.GetCurrentLocationAsync();
            if (location is null)
            {
                StatusMessage = AppResources.Request_LocationUnavailable;
                return;
            }

            var alert = await _alerts.CreateAlertAsync(location.Value.Latitude, location.Value.Longitude, SelectedType);
            ActiveAlertId = alert.AlertId;
            HasActiveAlert = true;
            StatusMessage = AppResources.Request_HelpRequested;
            FeedbackService.RequesterSent();
            await _navigation.GoToAsync($"{Routes.RequesterStatus}?alertId={alert.AlertId}");
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
            System.Diagnostics.Debug.WriteLine($"[RequestHelp] {ex}");
        }
        catch (Exception ex)
        {
            StatusMessage = AppResources.Request_Failed;
            System.Diagnostics.Debug.WriteLine($"[RequestHelp] {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task Cancel()
    {
        if (!HasActiveAlert) { await _navigation.GoToAsync(".."); return; }
        try { await _alerts.CancelAsync(ActiveAlertId, "Cancelled before dispatch"); } catch { }
        HasActiveAlert = false;
        StatusMessage = AppResources.Request_Cancelled;
        await _navigation.GoToAsync("..");
    }
}
