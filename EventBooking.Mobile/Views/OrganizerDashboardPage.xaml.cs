using EventBooking.Mobile.Controls;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class OrganizerDashboardPage : ContentPage
{
    private readonly OrganizerDashboardViewModel _viewModel;

    public OrganizerDashboardPage(OrganizerDashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Reload every time: data changes on other screens (bookings, cancellations, notifications).
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!OverlayPage.IsClosing) _viewModel.LoadCommand.Execute(null);
    }

    // The data reload runs through the button's Command; this only shows that it happened.
    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        await RefreshFeedback.PlayAsync(ContentScroll);
    }
}
