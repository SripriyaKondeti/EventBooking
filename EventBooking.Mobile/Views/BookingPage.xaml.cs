using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class BookingPage : ContentPage
{
    public BookingPage(BookingViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
