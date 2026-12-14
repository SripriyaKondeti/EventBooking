using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class AttendeesPage : ContentPage
{
    public AttendeesPage(AttendeesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
