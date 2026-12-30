using EventBooking.Mobile.Controls;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;

    public HomePage(HomeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        // The sections share one scroll area: start each at its top.
        viewModel.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(HomeViewModel.IsDashboardSelected))
                await ContentScroll.ScrollToAsync(0, 0, animated: false);
        };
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
