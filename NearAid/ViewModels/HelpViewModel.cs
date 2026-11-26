using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NearAid.Services;

namespace NearAid.ViewModels;

public partial class HelpViewModel : ObservableObject
{
    private readonly INavigationService _navigation;

    public HelpViewModel(INavigationService navigation)
    {
        _navigation = navigation;
    }

    // Which side of the Bystander/Medic switch is selected on this page.
    public bool IsBystanderMode => true;
    public bool IsMedicMode => false;

    // TODO: false while a request is already active (alert flow, Module C).
    [ObservableProperty]
    private bool _canRequest = true;

    [RelayCommand]
    private async Task RequestMedic()
    {
        // Module C: navigate to the requester status page (the alert lifecycle begins).
        // TODO: call the API to create the alert before navigating.
        await _navigation.GoToAsync(Routes.RequesterStatus);
    }

    [RelayCommand]
    private Task ShowBystander() => _navigation.GoToAsync($"//{Routes.Help}");

    [RelayCommand]
    private Task ShowMedic() => _navigation.GoToAsync($"//{Routes.MedicView}");
}