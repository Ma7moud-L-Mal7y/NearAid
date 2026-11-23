using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class SignUpViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public SignUpViewModel(INavigationService navigation)
    {
        _navigation = navigation;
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
    private Task SignUp()
    {
        // TODO: validate the fields and call the auth API first (Student A's work).
        return _navigation.GoToAsync(Routes.Authentication);
    }

    [RelayCommand]
    private Task GoToSignIn() => _navigation.GoToAsync(Routes.SignIn);
}
