using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class BookingConfirmationPage : ContentPage
{
    public BookingConfirmationPage(BookingConfirmationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
