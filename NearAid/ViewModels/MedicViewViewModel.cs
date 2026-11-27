using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class MedicViewViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly ISessionService _session;

    public MedicViewViewModel(INavigationService navigation, ISessionService session)
    {
        _navigation = navigation;
        _session = session;
    }

    // Which side of the Bystander/Medic switch is selected on this page.
    public bool IsBystanderMode => false;
    public bool IsMedicMode => true;

    /// <summary>First letter of the signed-in user's name (from SecureStorage).</summary>
    public string Initial => _session.IsSignedIn && !string.IsNullOrEmpty(_session.UserName)
        ? _session.UserName[..1].ToUpperInvariant()
        : "?";

    // --- Upcoming alert panel (a state of this page, not a separate page) ---
    // Set _hasAlert to true here to preview the panel until alerts arrive from SignalR/FCM.
    [ObservableProperty]
    private bool _hasAlert;

    [ObservableProperty]
    private string _alertDistance = string.Empty;

    [ObservableProperty]
    private string _alertEstimatedTime = string.Empty;

    [RelayCommand]
    private Task OpenProfile() =>
        _navigation.GoToAsync(_session.IsSignedIn ? Routes.Profile : Routes.SignUp);

    [RelayCommand]
    private Task ShowBystander() => _navigation.GoToAsync($"//{Routes.Help}");

    [RelayCommand]
    private Task ShowMedic() => _navigation.GoToAsync($"//{Routes.MedicView}");

    [RelayCommand]
    private async Task AcceptAlert()
    {
        // Module C: navigate to the medic status page after accepting.
        // TODO: first-accept-wins call to the API; then reveal the requester's location.
        HasAlert = false;
        await _navigation.GoToAsync(Routes.MedicStatus);
    }

    [RelayCommand]
    private void DeclineAlert()
    {
        HasAlert = false; // TODO: tell the server the medic declined.
    }
}
