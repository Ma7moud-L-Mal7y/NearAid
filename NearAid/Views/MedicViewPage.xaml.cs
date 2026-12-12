using NearAid.ViewModels;

namespace NearAid.Views;

public partial class MedicViewPage : ContentPage
{
    private readonly MedicViewViewModel _vm;
    public MedicViewPage(MedicViewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _vm = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.RefreshSessionAsync();
        _vm.StartTimer(Dispatcher);
        await _vm.LoadIncomingAlertsAsync();
    }
}
