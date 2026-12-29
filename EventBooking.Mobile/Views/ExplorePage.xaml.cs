using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class ExplorePage : ContentPage
{
    private readonly ExploreViewModel _viewModel;
    private bool _appeared;

    public ExplorePage(ExploreViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        // Every new page of results starts at the top.
        viewModel.PropertyChanged += async (_, e) =>
        {
            if (e.PropertyName == nameof(ExploreViewModel.CurrentPage))
                await ResultsScroll.ScrollToAsync(0, 0, animated: false);
        };
    }

    // Load once; pull to refresh reloads.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_appeared) _viewModel.LoadCommand.Execute(null);
        _appeared = true;
    }
}
