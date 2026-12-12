using NearAid.ViewModels;

namespace NearAid.Views;

public partial class AvailabilitySchedulePage : ContentPage
{
    public AvailabilitySchedulePage(AvailabilityScheduleViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
