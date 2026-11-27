using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class MedicViewViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public MedicViewViewModel(INavigationService navigation)
    {
        _navigation = navigation;
    }

    // Which side of the Bystander/Medic switch is selected on this page.
    public bool IsBystanderMode => false;
    public bool IsMedicMode => true;

    // TODO: first letter of the signed-in user's name (from the session service).
    public string Initial => "M";

    // TODO: replace with ISessionService.IsRegistered (Student A's auth work).
    // Set to true to test that the avatar opens the Profile page.
    private static bool IsRegistered => false;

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
        _navigation.GoToAsync(IsRegistered ? Routes.Profile : Routes.SignUp);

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
