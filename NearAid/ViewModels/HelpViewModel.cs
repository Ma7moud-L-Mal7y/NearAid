using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;
using NearAid.Shared.Constants;
using NearAid.Shared.Services;

namespace NearAid.ViewModels;

public partial class HelpViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly ISessionService? _session;

    public HelpViewModel(INavigationService navigation, IAlertService alerts, ISessionService? session = null)
    {
        _navigation = navigation;
        _session = session;
    }

    public bool IsBystanderMode => true;
    public bool IsMedicMode => false;
    public bool IsSignedIn => _session?.IsSignedIn == true;
    public bool ShowModeSwitch => false;
    public string AccountBadgeText => AppResources.Account_BystanderBadge;
    public string LanguageToggleLabel => LocalizationService.ToggleButtonLabel;

    public string Initial => _session is not null && _session.IsSignedIn && !string.IsNullOrEmpty(_session.UserName)
        ? _session.UserName[..1].ToUpperInvariant()
        : "?";

    public async Task RefreshSessionAsync()
    {
        if (_session is not null)
        {
            await _session.LoadSessionAsync();
            if (!_session.IsSignedIn)
            {
                await _navigation.GoToAsync($"//{Routes.SignIn}");
                return;
            }
            if (_session.Role == AppRoles.Medic)
            {
                await _navigation.GoToAsync($"//{Routes.MedicView}");
                return;
            }
        }

        OnPropertyChanged(nameof(Initial));
        OnPropertyChanged(nameof(IsSignedIn));
        OnPropertyChanged(nameof(ShowModeSwitch));
        OnPropertyChanged(nameof(AccountBadgeText));
        OnPropertyChanged(nameof(LanguageToggleLabel));
    }

    [RelayCommand]
    private Task ToggleLanguage() => LocalizationService.ToggleLanguageAsync();

    [ObservableProperty]
    private bool _canRequest = true;

    public string CallAmbulanceButtonText => string.Format(AppResources.Request_CallAmbulanceButton, ApiConfig.EmergencyNumber);

    [RelayCommand]
    private Task OpenProfile() => _navigation.GoToAsync(_session?.IsSignedIn == true ? Routes.Profile : Routes.SignUp);

    [RelayCommand]
    private Task OpenSettings() => _navigation.GoToAsync(Routes.Settings);

    [RelayCommand]
    private async Task CallAmbulance()
    {
        try { await Launcher.Default.OpenAsync($"tel:{ApiConfig.EmergencyNumber}"); }
        catch { /* Dialer unavailable on device */ }
    }

    [RelayCommand]
    private async Task RequestMedic()
    {
        await _navigation.GoToAsync(Routes.RequestHelp);
    }

    [RelayCommand]
    private Task ShowBystander() => _navigation.GoToAsync($"//{Routes.Help}");

    [RelayCommand]
    private Task ShowMedic() => _navigation.GoToAsync($"//{Routes.MedicView}");
}
