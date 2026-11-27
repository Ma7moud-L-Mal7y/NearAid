using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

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

    [ObservableProperty] private string _phone = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private DateTime _dateOfBirth = DateTime.Today;

    // A date of birth cannot be in the future.
    public DateTime MaxBirthDate => DateTime.Today;

    [ObservableProperty] private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    [RelayCommand]
    private Task Close() => _navigation.GoToAsync("..");

    [RelayCommand]
    private async Task SignUp()
    {
        if (IsBusy)
            return;

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var error = await _auth.SignUpAsync(Phone, Name, Email, Password, DateOfBirth);
            if (error is not null)
            {
                ErrorMessage = error;
                return;
            }

            await _navigation.GoToAsync(Routes.Authentication);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task GoToSignIn() => _navigation.GoToAsync(Routes.SignIn);
}
