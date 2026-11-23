using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class SignInViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public SignInViewModel(INavigationService navigation)
    {
        _navigation = navigation;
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
    private Task SignIn()
    {
        // TODO: call the auth API first (Student A's work). Success goes to the medic view.
        return _navigation.GoToAsync($"//{Routes.MedicView}");
    }

    // SignUp opened this page, so ".." returns to it instead of stacking another copy.
    [RelayCommand]
    private Task GoToSignUp() => _navigation.GoToAsync("..");
}
