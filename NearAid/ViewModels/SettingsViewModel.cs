using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private bool _initializing = true;

    public SettingsViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        _emergencyNumber = Preferences.Default.Get("emergency_number", ApiConfig.EmergencyNumber);
        _notificationsEnabled = Preferences.Default.Get("notifications_enabled", true);
        _soundEnabled = Preferences.Default.Get("sound_enabled", true);
        _isArabic = LocalizationService.IsArabic;
        _serverUrl = ApiConfig.CustomBaseUrl ?? string.Empty;
        _initializing = false;
    }

    [ObservableProperty] private string _emergencyNumber;
    [ObservableProperty] private bool _notificationsEnabled;
    [ObservableProperty] private bool _soundEnabled;
    [ObservableProperty] private bool _isArabic;
    [ObservableProperty] private string _serverUrl;
    [ObservableProperty] private string _savedMessage = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;

    public bool HasSavedMessage => !string.IsNullOrWhiteSpace(SavedMessage);
    partial void OnSavedMessageChanged(string value) => OnPropertyChanged(nameof(HasSavedMessage));

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);
    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasErrorMessage));

    partial void OnIsArabicChanged(bool value)
    {
        if (_initializing) return;
        _ = LocalizationService.SetLanguageAsync(value ? "ar" : "en", reloadShell: true);
    }

    public string ApiBaseUrl => ApiConfig.BaseUrl;
    public string AppVersion => "1.0";

    [RelayCommand]
    private void Save()
    {
        if (!ApiConfig.TryNormalizeBaseUrl(ServerUrl, out var normalizedUrl))
        {
            SavedMessage = string.Empty;
            ErrorMessage = "Enter a valid http:// or https:// server URL (or leave blank for default).";
            return;
        }

        ErrorMessage = string.Empty;
        ApiConfig.CustomBaseUrl = normalizedUrl;
        ServerUrl = normalizedUrl;
        OnPropertyChanged(nameof(ApiBaseUrl));

        var num = string.IsNullOrWhiteSpace(EmergencyNumber) ? "123" : EmergencyNumber.Trim();
        EmergencyNumber = num;
        ApiConfig.EmergencyNumber = num;
        Preferences.Default.Set("emergency_number", num);
        Preferences.Default.Set("notifications_enabled", NotificationsEnabled);
        Preferences.Default.Set("sound_enabled", SoundEnabled);
        SavedMessage = AppResources.Settings_Saved;
    }

    [RelayCommand]
    private void ResetServerUrl()
    {
        ErrorMessage = string.Empty;
        ServerUrl = string.Empty;
        ApiConfig.CustomBaseUrl = null;
        OnPropertyChanged(nameof(ApiBaseUrl));
        SavedMessage = "Server URL reset to default.";
    }

    [RelayCommand]
    private Task GoBack() => _navigation.GoToAsync("..");
}
