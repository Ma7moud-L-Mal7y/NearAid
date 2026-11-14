using NearAid.ViewModels;

namespace NearAid.Views;

public partial class MedicViewPage : ContentPage
{
    public MedicViewPage(MedicViewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}