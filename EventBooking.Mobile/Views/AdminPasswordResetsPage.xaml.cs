using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class AdminPasswordResetsPage : ContentPage
{
    private readonly AdminPasswordResetsViewModel _viewModel;

    public AdminPasswordResetsPage(AdminPasswordResetsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Reload each time: new requests can arrive while the admin is elsewhere.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
