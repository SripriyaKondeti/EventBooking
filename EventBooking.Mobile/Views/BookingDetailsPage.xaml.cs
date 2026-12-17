using EventBooking.Mobile.Controls;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class BookingDetailsPage : ContentPage
{
    private readonly BookingDetailsViewModel _viewModel;
    private bool _appeared;

    public BookingDetailsPage(BookingDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // The first load comes from the navigation parameter; reload when coming back (e.g. after booking or cancelling).
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_appeared && !OverlayPage.IsClosing) _viewModel.LoadCommand.Execute(null);
        _appeared = true;
    }
}
