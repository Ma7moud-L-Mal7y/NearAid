using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;
using NearAid.Shared.Constants;

namespace NearAid.ViewModels;

public partial class SignUpViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly IAuthService _auth;

    public SignUpViewModel(INavigationService navigation, IAuthService auth)
    {
        _navigation = navigation;
        _auth = auth;
    }

    [ObservableProperty] private string _fullName = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private bool _isMedic;
    [ObservableProperty] private bool _isRequester = true;
    [ObservableProperty] private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    private string SelectedRole => IsMedic ? AppRoles.Medic : AppRoles.Requester;

    [RelayCommand]
    private void SelectRequester()
    {
        IsRequester = true;
        IsMedic = false;
    }

    [RelayCommand]
    private void SelectMedic()
    {
        IsMedic = true;
        IsRequester = false;
    }

    [RelayCommand]
    private Task Close() => _navigation.GoToAsync("..");

    [RelayCommand]
    private async Task SignUp()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var result = await _auth.SignUpAsync(FullName, Email, Password, SelectedRole);
            if (!result.Success)
            {
                ErrorMessage = result.ErrorMessage ?? "Sign up failed.";
                return;
            }

            var role = result.Response?.Role ?? SelectedRole;
            if (role == AppRoles.Medic)
                await _navigation.GoToAsync(Routes.Authentication);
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
    private Task GoToSignIn() => _navigation.GoToAsync("..");
}
