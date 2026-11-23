using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Resources.Strings;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class ProfileViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public ProfileViewModel(INavigationService navigation)
    {
        _navigation = navigation;
    }

    // TODO: first letter of the signed-in user's name (from the session service).
    public string Initial => "M";

    // Module B: availability lasts only for the current hour.
    // TODO: the real value comes from the availability endpoint and the hourly check-in.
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
            return string.Format(AppResources.Profile_AvailableUntil, endOfHour.ToString("t"));
        }
    }

    [RelayCommand]
    private Task GoBack() => _navigation.GoToAsync("..");

    [RelayCommand]
    private void OpenSettings()
    {
        // TODO: settings page (not designed yet).
    }

    [RelayCommand]
    private void OpenAccessibility()
    {
        // TODO: accessibility settings (not designed yet).
    }

    [RelayCommand]
    private void AddCertification()
    {
        // TODO: add a certification (shares logic with the Authentication page).
    }
}
