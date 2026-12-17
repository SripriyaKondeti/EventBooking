using EventBooking.Mobile.Controls;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class ProfilePage : ContentPage
{
    private readonly ProfileViewModel _viewModel;

    public ProfilePage(ProfileViewModel viewModel)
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
}
