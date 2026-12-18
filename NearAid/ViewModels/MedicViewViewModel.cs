using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;
using NearAid.Shared.Services;

namespace NearAid.ViewModels;

public partial class MedicViewViewModel : ObservableObject, IDisposable
{
    private readonly INavigationService _navigation;
    private readonly ISessionService _session;
    private readonly IAlertService _alerts;
    private readonly IDialogService _dialogs;
    private readonly IAlertTimingService? _timing;
    private IDispatcherTimer? _timer;

    public MedicViewViewModel(
        INavigationService navigation,
        ISessionService session,
        IAlertService alerts,
        IDialogService dialogs,
        IAlertTimingService? timing = null)
    {
        _navigation = navigation;
        _session = session;
        _alerts = alerts;
        _dialogs = dialogs;
        _timing = timing;
        _alerts.IncomingAlert += OnIncomingAlert;
        _alerts.AlertChanged += OnAlertChanged;
    }

    public bool IsBystanderMode => false;
    public bool IsMedicMode => true;
    public bool IsSignedIn => _session.IsSignedIn;
    public bool ShowModeSwitch => false;
    public string AccountBadgeText => AppResources.Account_MedicBadge;
    public string LanguageToggleLabel => LocalizationService.ToggleButtonLabel;

    public string Initial => _session.IsSignedIn && !string.IsNullOrEmpty(_session.UserName)
        ? _session.UserName[..1].ToUpperInvariant()
        : "?";

    public async Task RefreshSessionAsync()
    {
        await _session.LoadSessionAsync();
        if (!_session.IsSignedIn)
        {
            await _navigation.GoToAsync($"//{Routes.SignIn}");
            return;
        }
        if (_session.Role != NearAid.Shared.Constants.AppRoles.Medic)
        {
            await _navigation.GoToAsync($"//{Routes.Help}");
            return;
        }

        OnPropertyChanged(nameof(Initial));
        OnPropertyChanged(nameof(IsSignedIn));
        OnPropertyChanged(nameof(ShowModeSwitch));
        OnPropertyChanged(nameof(AccountBadgeText));
        OnPropertyChanged(nameof(LanguageToggleLabel));
    }

    [RelayCommand]
    private Task ToggleLanguage() => LocalizationService.ToggleLanguageAsync();

    [RelayCommand]
    private Task OpenSettings() => _navigation.GoToAsync(Routes.Settings);

    [RelayCommand]
    private Task OpenSchedule() => _navigation.GoToAsync(Routes.AvailabilitySchedule);

    public bool IsDebugBuild =>
#if DEBUG
        true;
#else
        false;
#endif

    public bool IsMockMode => IsDebugBuild && ApiConfig.UseMockAlerts;
    public bool IsRealMode => !ApiConfig.UseMockAlerts;

    [ObservableProperty] private bool _hasAlert;
    [ObservableProperty] private int _alertId;
    [ObservableProperty] private string _alertTypeIcon = "🚑";
    [ObservableProperty] private string _alertTypeLabel = string.Empty;
    [ObservableProperty] private string _alertDistance = string.Empty;
    [ObservableProperty] private string _alertElapsed = "00:00";
    [ObservableProperty] private string _actionMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;
    public bool HasActionMessage => !string.IsNullOrWhiteSpace(ActionMessage);

    partial void OnActionMessageChanged(string value) => OnPropertyChanged(nameof(HasActionMessage));

    public void StartTimer(IDispatcher dispatcher)
    {
        if (_timer is not null) return;
        _timer = dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (_, _) => UpdateElapsed();
        _timer.Start();
    }

    private DateTime _createdAtUtc;

    private void OnIncomingAlert(IncomingAlertEvent incoming)
    {
        RunOnMain(() =>
        {
            AlertId = incoming.AlertId;
            _createdAtUtc = incoming.CreatedAt == default ? DateTime.UtcNow : incoming.CreatedAt;
            AlertDistance = $"~{Math.Max(50, (int)incoming.DistanceMeters)} m";
            AlertTypeLabel = GetTypeLabel(incoming.EmergencyType);
            AlertTypeIcon = GetTypeIcon(incoming.EmergencyType);
            ActionMessage = string.Empty;
            HasAlert = true;
            UpdateElapsed();
            FeedbackService.IncomingAlert();
            _timing?.Record(incoming.AlertId, "Medic", "incoming_alert_displayed", incoming.EmergencyType);
        });
    }

    private void OnAlertChanged(NearAid.Shared.DTOs.AlertResponse alert)
    {
        if (alert.AlertId != AlertId) return;
        RunOnMain(() =>
        {
            if (alert.Status is Shared.Enums.AlertStatus.Cancelled or Shared.Enums.AlertStatus.Closed or Shared.Enums.AlertStatus.FalseAlarm)
            {
                HasAlert = false;
                ActionMessage = AppResources.Medic_AlertNoLongerActive;
            }
        });
    }

    private void UpdateElapsed()
    {
        if (!HasAlert) return;
        var elapsed = DateTime.UtcNow - _createdAtUtc;
        if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
        AlertElapsed = elapsed.ToString(@"mm\:ss");
    }

    [RelayCommand]
    private Task OpenProfile() => _navigation.GoToAsync(_session.IsSignedIn ? Routes.Profile : Routes.SignUp);

    [RelayCommand]
    private Task ShowBystander() => _navigation.GoToAsync($"//{Routes.Help}");

    [RelayCommand]
    private Task ShowMedic() => _navigation.GoToAsync($"//{Routes.MedicView}");

    [RelayCommand]
    private async Task AcceptAlert()
    {
        if (IsBusy || AlertId <= 0) return;
        IsBusy = true;
        try
        {
            _timing?.Record(AlertId, "Medic", "accept_tap");
            var result = await _alerts.AcceptAlertAsync(AlertId);
            _timing?.Record(AlertId, "Medic", "accept_response", result.Success ? "ok" : result.Message);
            if (!result.Success)
            {
                ActionMessage = result.Message ?? AppResources.Medic_AlertNoLongerActive;
                HasAlert = false;
                return;
            }
            ActionMessage = AppResources.Medic_AlertAccepted;
            HasAlert = false;
            FeedbackService.MedicAction();
            await _navigation.GoToAsync($"{Routes.MedicStatus}?alertId={AlertId}");
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task DeclineAlert()
    {
        if (IsBusy || AlertId <= 0) return;
        IsBusy = true;
        try
        {
            _timing?.Record(AlertId, "Medic", "decline_tap");
            var result = await _alerts.DeclineAlertAsync(AlertId);
            _timing?.Record(AlertId, "Medic", "decline_response", result.Success ? "ok" : result.Message);
            HasAlert = false;
            ActionMessage = result.Success ? AppResources.Medic_AlertDeclined : (result.Message ?? AppResources.Medic_AlertNoLongerActive);
            if (result.Success) FeedbackService.MedicAction();
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task LoadIncomingAlertsAsync()
    {
        if (_alerts is not RealAlertService realAlerts)
            return;

        if (!_session.IsSignedIn)
        {
            ActionMessage = "Please sign in as an approved Medic to check for alerts.";
            return;
        }

        IsBusy = true;
        ActionMessage = string.Empty;
        try
        {
            var incoming = await realAlerts.GetIncomingAlertsAsync();
            var first = incoming.FirstOrDefault();
            if (first is not null)
            {
                OnIncomingAlert(new IncomingAlertEvent
                {
                    AlertId = first.AlertId,
                    EmergencyType = string.IsNullOrWhiteSpace(first.Notes) ? "Other" : first.Notes!,
                    DistanceMeters = first.DistanceMeters,
                    CreatedAt = first.CreatedAt
                });
            }
            else
            {
                ActionMessage = AppResources.Medic_NoIncomingAlerts;
            }
        }
        catch (Exception ex)
        {
            ActionMessage = $"Could not check alerts: {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"[MedicView] LoadIncomingAlertsAsync failed: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SimulateIncomingAlert()
    {
        if (!IsDebugBuild) return;
        if (_alerts is MockAlertService mock)
        {
            var alert = mock.SimulateIncomingAlert("Breathing");
            AlertId = alert.AlertId;
        }
        else
            ActionMessage = "Mock alerts are disabled.";
    }

    [RelayCommand]
    private void SimulateTakenAlert()
    {
        if (!IsDebugBuild) return;
        if (_alerts is MockAlertService mock)
        {
            if (AlertId <= 0) { var a = mock.SimulateIncomingAlert("Other"); AlertId = a.AlertId; }
            mock.SimulateAlertTaken(AlertId);
            ActionMessage = AppResources.Medic_AlertAlreadyTaken;
            HasAlert = false;
        }
    }

    [RelayCommand]
    private void SimulateCancelledAlert()
    {
        if (!IsDebugBuild) return;
        if (_alerts is MockAlertService mock)
        {
            if (AlertId <= 0) { var a = mock.SimulateIncomingAlert("Other"); AlertId = a.AlertId; }
            mock.SimulateAlertCancelled(AlertId);
            ActionMessage = AppResources.Medic_AlertCancelled;
            HasAlert = false;
        }
    }

    private static string GetTypeLabel(string? type) => (type ?? "").ToLowerInvariant() switch
    {
        "breathing" => AppResources.Request_TypeBreathing,
        "injury" => AppResources.Request_TypeInjury,
        "unconscious" => AppResources.Request_TypeUnconscious,
        _ => AppResources.Request_TypeOther
    };

    private static string GetTypeIcon(string? type) => (type ?? "").ToLowerInvariant() switch
    {
        "breathing" => "🫁",
        "injury" => "🩹",
        "unconscious" => "⚠️",
        _ => "🚑"
    };

    private static void RunOnMain(Action action)
    {
        try { if (MainThread.IsMainThread) { action(); return; } MainThread.BeginInvokeOnMainThread(action); }
        catch { action(); }
    }

    public void Dispose()
    {
        _alerts.IncomingAlert -= OnIncomingAlert;
        _alerts.AlertChanged -= OnAlertChanged;
        _timer?.Stop();
    }
}
