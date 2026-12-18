using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class AvailabilityScheduleViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public AvailabilityScheduleViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        _quietHoursEnabled = Preferences.Default.Get("quiet_hours_enabled", false);
        _unavailableFrom = TimeSpan.FromMinutes(Preferences.Default.Get("quiet_hours_start_minutes", 22 * 60)); // 10:00 PM
        _unavailableUntil = TimeSpan.FromMinutes(Preferences.Default.Get("quiet_hours_end_minutes", 8 * 60));  // 8:00 AM
    }

    [ObservableProperty] private bool _quietHoursEnabled;
    [ObservableProperty] private TimeSpan _unavailableFrom;
    [ObservableProperty] private TimeSpan _unavailableUntil;
    [ObservableProperty] private string _savedMessage = string.Empty;

    public bool HasSavedMessage => !string.IsNullOrWhiteSpace(SavedMessage);
    partial void OnSavedMessageChanged(string value) => OnPropertyChanged(nameof(HasSavedMessage));

    [RelayCommand]
    private void Save()
    {
        Preferences.Default.Set("quiet_hours_enabled", QuietHoursEnabled);
        Preferences.Default.Set("quiet_hours_start_minutes", (int)UnavailableFrom.TotalMinutes);
        Preferences.Default.Set("quiet_hours_end_minutes", (int)UnavailableUntil.TotalMinutes);

        var culture = NearAid.Resources.Strings.AppResources.Culture;
        SavedMessage = QuietHoursEnabled
            ? $"Saved: no hourly check-ins from {DateTime.Today.Add(UnavailableFrom).ToString("t", culture)} to {DateTime.Today.Add(UnavailableUntil).ToString("t", culture)}."
            : "Saved: quiet hours disabled.";
    }

    [RelayCommand]
    private Task GoBack() => _navigation.GoToAsync("..");
}
