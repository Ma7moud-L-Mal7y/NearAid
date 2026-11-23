using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class AuthenticationViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public AuthenticationViewModel(INavigationService navigation)
    {
        _navigation = navigation;
    }

    // TODO: true only once the required documents are added (Student A's work).
    [ObservableProperty]
    private bool _canSubmit = true;

    [ObservableProperty] private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    [RelayCommand]
    private Task Close() => _navigation.GoToAsync("..");

    [RelayCommand]
    private void ScanId()
    {
        // TODO: capture the ID document and upload it.
    }

    [RelayCommand]
    private void AddCertifications()
    {
        // TODO: pick and upload certification files.
    }

    [RelayCommand]
    private void StartSkillTest()
    {
        // TODO: open the skill test.
    }

    [RelayCommand]
    private Task Submit()
    {
        // TODO: submit the verification request; the admin approves or rejects it later.
        return _navigation.GoToAsync($"//{Routes.MedicView}");
    }
}
