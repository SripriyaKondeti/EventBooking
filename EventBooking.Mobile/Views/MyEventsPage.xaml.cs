using EventBooking.Mobile.Controls;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class MyEventsPage : ContentPage
{
    private readonly MyEventsViewModel _viewModel;

    public MyEventsPage(MyEventsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Reload every time: events change in the editor and bookings change seats.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!OverlayPage.IsClosing) _viewModel.LoadCommand.Execute(null);
    }
}
