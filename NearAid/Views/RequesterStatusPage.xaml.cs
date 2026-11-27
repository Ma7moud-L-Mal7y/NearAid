using NearAid.ViewModels;

namespace NearAid.Views;

public partial class RequesterStatusPage : ContentPage
{
    public RequesterStatusPage(RequesterStatusViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
