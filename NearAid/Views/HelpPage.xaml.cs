using NearAid.ViewModels;

namespace NearAid.Views;

public partial class HelpPage : ContentPage
{
    private readonly HelpViewModel _vm;

    public HelpPage(HelpViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _vm = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.RefreshSessionAsync();
    }
}
