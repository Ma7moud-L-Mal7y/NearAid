using NearAid.ViewModels;

namespace NearAid.Views;

public partial class RequestHelpPage : ContentPage
{
    public RequestHelpPage(RequestHelpViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
