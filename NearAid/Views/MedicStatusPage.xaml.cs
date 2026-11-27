using NearAid.ViewModels;

namespace NearAid.Views;

public partial class MedicStatusPage : ContentPage
{
    public MedicStatusPage(MedicStatusViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
