using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;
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

    // Which side of the Bystander/Medic switch is selected on this page.
    public bool IsBystanderMode => true;
    public bool IsMedicMode => false;
    public string Initial => _session is not null && _session.IsSignedIn && !string.IsNullOrEmpty(_session.UserName)
        ? _session.UserName[..1].ToUpperInvariant()
        : "?";

    public async Task RefreshSessionAsync()
    {
        if (_session is not null)
            await _session.LoadSessionAsync();
        OnPropertyChanged(nameof(Initial));
    }

    [ObservableProperty]
    private bool _canRequest = true;

    [RelayCommand]
    private Task OpenProfile() => _navigation.GoToAsync(_session?.IsSignedIn == true ? Routes.Profile : Routes.SignUp);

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
