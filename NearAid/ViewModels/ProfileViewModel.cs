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

    public ProfileViewModel(
        INavigationService navigation,
        ISessionService session,
        ICheckInService checkIn,
        ILocationService location)
    {
        _navigation = navigation;
        _session = session;
        _checkIn = checkIn;
        _location = location;
        _isAvailable = _checkIn.IsRunning;
    }

    /// <summary>First letter of the signed-in user's name (from SecureStorage).</summary>
    public string Initial => string.IsNullOrEmpty(_session.UserName)
        ? "?"
        : _session.UserName[..1].ToUpperInvariant();

    // Module B: availability lasts only for the current hour.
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

    /// <summary>
    /// Called by the MVVM toolkit when <see cref="IsAvailable"/> changes.
    /// Starts or stops the hourly check-in notification cycle and requests
    /// location permission when needed.
    /// </summary>
    partial void OnIsAvailableChanged(bool value)
    {
        if (value)
        {
            // Fire-and-forget: request location then start the check-in cycle.
            _ = StartAvailabilityAsync();
        }
        else
        {
            _checkIn.StopCheckIn();
        }
    }

    private async Task StartAvailabilityAsync()
    {
        var granted = await _location.RequestLocationPermissionAsync();
        if (!granted)
        {
            // Permission denied: revert the toggle.
            IsAvailable = false;
            return;
        }

        _checkIn.StartCheckIn();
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
