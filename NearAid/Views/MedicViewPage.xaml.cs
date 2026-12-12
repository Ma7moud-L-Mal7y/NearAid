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

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.StartTimer(Dispatcher);
        _ = _vm.LoadIncomingAlertsAsync();
    }
}
