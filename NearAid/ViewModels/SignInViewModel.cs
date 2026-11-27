using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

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

    // Email address or phone number: one field.
    [ObservableProperty] private string _identifier = string.Empty;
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
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var error = await _auth.SignInAsync(Identifier, Password);
            if (error is not null)
            {
                ErrorMessage = error;
                return;
            }

            await _navigation.GoToAsync($"//{Routes.MedicView}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // SignUp opened this page, so ".." returns to it instead of stacking another copy.
    [RelayCommand]
    private Task GoToSignUp() => _navigation.GoToAsync("..");
}
