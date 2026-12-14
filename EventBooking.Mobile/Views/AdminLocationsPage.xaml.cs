using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class AdminLocationsPage : ContentPage
{
    private readonly AdminLocationsViewModel _viewModel;
    private bool _appeared;

    public AdminLocationsPage(AdminLocationsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Load once; pull to refresh reloads.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_appeared) _viewModel.LoadCommand.Execute(null);
        _appeared = true;
    }
}
