using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;
using NearAid.Shared.Constants;

namespace NearAid.ViewModels;

public partial class SignInViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly IAuthService _auth;

    public SignInViewModel(INavigationService navigation, IAuthService auth)
    {
        _navigation = navigation;
        _auth = auth;
    }

    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    [RelayCommand]
    private Task Close() => _navigation.GoToAsync("..");

    [RelayCommand]
    private async Task SignIn()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var result = await _auth.SignInAsync(Email, Password);
            if (!result.Success)
            {
                ErrorMessage = result.ErrorMessage ?? "Sign in failed.";
                return;
            }

            var role = result.Response?.Role;
            if (role == AppRoles.Medic)
                await _navigation.GoToAsync($"//{Routes.MedicView}");
            else
                await _navigation.GoToAsync($"//{Routes.Help}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    public string LanguageToggleLabel => LocalizationService.ToggleButtonLabel;

    [RelayCommand]
    private Task ToggleLanguage() => LocalizationService.ToggleLanguageAsync();

    [RelayCommand]
    private Task GoToSignUp() => _navigation.GoToAsync(Routes.SignUp);
}
