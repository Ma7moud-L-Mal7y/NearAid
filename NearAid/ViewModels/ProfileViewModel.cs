using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class ProfileViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly ISessionService _session;
    private readonly ICheckInService _checkIn;
    private readonly ILocationService _location;
    private readonly IAvailabilityApi _availabilityApi;
    private readonly IAuthService _auth;
    private readonly IDialogService? _dialogs;

    public ProfileViewModel(
        INavigationService navigation,
        ISessionService session,
        ICheckInService checkIn,
        ILocationService location,
        IAvailabilityApi availabilityApi,
        IAuthService auth,
        IDialogService? dialogs = null)
    {
        _navigation = navigation;
        _session = session;
        _checkIn = checkIn;
        _location = location;
        _availabilityApi = availabilityApi;
        _auth = auth;
        _dialogs = dialogs;
        _isAvailable = _checkIn.IsRunning;
    }

    public string Initial => string.IsNullOrWhiteSpace(_session.UserName) ? "?" : _session.UserName[..1].ToUpperInvariant();
    public string UserName => string.IsNullOrWhiteSpace(_session.UserName) ? AppResources.Profile_Title : _session.UserName;
    public string UserEmail => string.IsNullOrWhiteSpace(_session.Email) ? "—" : _session.Email;
    public bool IsMedic => _session.IsSignedIn && _session.Role == NearAid.Shared.Constants.AppRoles.Medic;
    public string HeaderTitle => IsMedic ? AppResources.Medic_Title : AppResources.Account_BystanderBadge;
    public string AccountBadgeText => IsMedic ? AppResources.Account_MedicBadge : AppResources.Account_BystanderBadge;
    public string LanguageToggleLabel => LocalizationService.ToggleButtonLabel;

    public async Task RefreshSessionAsync()
    {
        await _session.LoadSessionAsync();
        OnPropertyChanged(nameof(Initial));
        OnPropertyChanged(nameof(UserName));
        OnPropertyChanged(nameof(UserEmail));
        OnPropertyChanged(nameof(IsMedic));
        OnPropertyChanged(nameof(HeaderTitle));
        OnPropertyChanged(nameof(AccountBadgeText));
        OnPropertyChanged(nameof(LanguageToggleLabel));
    }

    [RelayCommand]
    private Task ToggleLanguage() => LocalizationService.ToggleLanguageAsync();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvailableUntil))]
    [NotifyPropertyChangedFor(nameof(AvailableUntilText))]
    private bool _isAvailable;

    public bool HasAvailableUntil => IsAvailable;
    public string AvailableUntilText
    {
        get
        {
            var now = DateTime.Now;
            var endOfHour = now.Date.AddHours(now.Hour + 1);
            return string.Format(AppResources.Profile_AvailableUntil, endOfHour.ToString("t", AppResources.Culture));
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    partial void OnIsAvailableChanged(bool value)
    {
        _ = value ? StartAvailabilityAsync() : StopAvailabilityAsync();
    }

    private async Task StartAvailabilityAsync()
    {
        ErrorMessage = string.Empty;

        if (!_session.IsSignedIn)
        {
            ErrorMessage = "Please sign in again.";
            IsAvailable = false;
            return;
        }

        var granted = await _location.RequestLocationPermissionAsync();
        if (!granted)
        {
            ErrorMessage = "Location permission is required.";
            IsAvailable = false;
            return;
        }

        var location = await _location.GetCurrentLocationAsync();
        if (location is null)
        {
            ErrorMessage = "Could not get your current location.";
            IsAvailable = false;
            return;
        }

        var result = await _availabilityApi.UpdateAvailabilityAsync(location.Value.Latitude, location.Value.Longitude, true);
        if (!result.Success)
        {
            ErrorMessage = result.ErrorMessage ?? "Could not update availability.";
            if (result.Unauthorized)
            {
                await _auth.SignOutAsync();
                await _navigation.GoToAsync(Routes.SignIn);
            }
            IsAvailable = false;
            return;
        }

        _checkIn.StartCheckIn();
        await MaybePromptBatteryOptimizationAsync();
    }

    private async Task StopAvailabilityAsync()
    {
        ErrorMessage = string.Empty;
        _checkIn.StopCheckIn();

        var location = await _location.GetCurrentLocationAsync();
        var lat = location?.Latitude ?? 0;
        var lon = location?.Longitude ?? 0;
        var result = await _availabilityApi.UpdateAvailabilityAsync(lat, lon, false);
        if (!result.Success && result.Unauthorized)
        {
            await _auth.SignOutAsync();
            await _navigation.GoToAsync(Routes.SignIn);
        }
    }

    private static Task MaybePromptBatteryOptimizationAsync()
    {
#if ANDROID
        const string promptedKey = "battery_opt_prompted";
        if (Preferences.Default.Get(promptedKey, false))
            return Task.CompletedTask;

        Preferences.Default.Set(promptedKey, true);
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                if (!OperatingSystem.IsAndroidVersionAtLeast(23))
                    return;

                var context = global::Android.App.Application.Context;
                var pm = (global::Android.OS.PowerManager?)context.GetSystemService(global::Android.Content.Context.PowerService);
                var packageName = context.PackageName;
                if (string.IsNullOrWhiteSpace(packageName))
                    return;
                if (pm?.IsIgnoringBatteryOptimizations(packageName) == true)
                    return;

                var intent = new global::Android.Content.Intent(global::Android.Provider.Settings.ActionRequestIgnoreBatteryOptimizations);
                intent.SetData(global::Android.Net.Uri.Parse($"package:{packageName}"));
                intent.AddFlags(global::Android.Content.ActivityFlags.NewTask);
                context.StartActivity(intent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BatteryOpt] Prompt failed: {ex.Message}");
            }
        });
#endif
        return Task.CompletedTask;
    }

    [RelayCommand] private Task GoBack() => _navigation.GoToAsync("..");
    [RelayCommand] private Task OpenSettings() => _navigation.GoToAsync(Routes.Settings);
    [RelayCommand] private Task OpenAccessibility() => _navigation.GoToAsync(Routes.AvailabilitySchedule);
    [RelayCommand] private Task AddCertification() => _navigation.GoToAsync(Routes.Authentication);

    [RelayCommand]
    private async Task SignOut()
    {
        await _auth.SignOutAsync();
        await _navigation.GoToAsync($"//{Routes.SignIn}");
    }
}
