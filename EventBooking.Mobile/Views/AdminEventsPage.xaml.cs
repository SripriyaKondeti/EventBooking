using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class AdminEventsPage : ContentPage
{
    private readonly AdminEventsViewModel _viewModel;
    private bool _appeared;

    public AdminEventsPage(AdminEventsViewModel viewModel)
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
