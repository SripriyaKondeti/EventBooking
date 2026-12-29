using EventBooking.Mobile.Controls;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using EventBooking.Mobile.Views;

namespace EventBooking.Mobile;

public partial class AppShell : Shell
{
    private readonly AppShellViewModel _viewModel;

    public AppShell(AppShellViewModel viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        BindingContext = viewModel;
        RegisterRoutes();

        // Once the window is shown: restore the session, then open Home or Login.
        Loaded += OnFirstLoaded;
        async void OnFirstLoaded(object? sender, EventArgs e)
        {
            Loaded -= OnFirstLoaded;
            await viewModel.StartAsync();
        }
    }

    /// <summary>
    /// Gives every page you can leave a visible Back button in its header:
    /// pushed pages go back one step, and the other main pages (My Events, Explore, My Bookings) go back to
    /// the role's Home. There is no tab row: each Home links to these pages from its sidebar.
    /// </summary>
    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);

        if (CurrentPage is not { } page) return;

        // Coming back to a page: keep the header it already has.
        if (args.Source is ShellNavigationSource.Pop or ShellNavigationSource.PopToRoot) return;

        if (Navigation.NavigationStack.Count > 1)
        {
            // Pages that deliberately have no way back (Booking confirmation) keep it that way.
            if (GetBackButtonBehavior(page) is { IsVisible: false }) return;

            SetBackButtonBehavior(page, new BackButtonBehavior { IsVisible = false }); // replaced by the button below
            SetTitleView(page, new BackTitleView(page, new Command(async () => await GoToAsync(".."))));
        }
        else
        {
            SetTitleView(page, page switch
            {
                StartupPage or LoginPage => null,
                HomePage or OrganizerDashboardPage or AdminDashboardPage => new BackTitleView(page, back: null),
                _ => new BackTitleView(page, new Command(async () => await GoToAsync(_viewModel.HomeRoute))),
            });
        }
    }

    /// <summary>Pages pushed on top of the tabs.</summary>
    private static void RegisterRoutes()
    {
        Routing.RegisterRoute(AppRoutes.Register, typeof(RegisterPage));
        Routing.RegisterRoute(AppRoutes.ForgotPassword, typeof(ForgotPasswordPage));
        Routing.RegisterRoute(AppRoutes.EventDetails, typeof(EventDetailsPage));
        Routing.RegisterRoute(AppRoutes.Booking, typeof(BookingPage));
        Routing.RegisterRoute(AppRoutes.BookingConfirmation, typeof(BookingConfirmationPage));
        Routing.RegisterRoute(AppRoutes.BookingDetails, typeof(BookingDetailsPage));
        Routing.RegisterRoute(AppRoutes.EventEditor, typeof(EventEditorPage));
        Routing.RegisterRoute(AppRoutes.Attendees, typeof(AttendeesPage));
        Routing.RegisterRoute(AppRoutes.Profile, typeof(ProfilePage));
        Routing.RegisterRoute(AppRoutes.Notifications, typeof(NotificationsPage));
        Routing.RegisterRoute(AppRoutes.ChangePassword, typeof(ChangePasswordPage));
        Routing.RegisterRoute(AppRoutes.AdminUsers, typeof(AdminUsersPage));
        Routing.RegisterRoute(AppRoutes.AdminCategories, typeof(AdminCategoriesPage));
        Routing.RegisterRoute(AppRoutes.AdminLocations, typeof(AdminLocationsPage));
        Routing.RegisterRoute(AppRoutes.AdminEvents, typeof(AdminEventsPage));
        Routing.RegisterRoute(AppRoutes.AdminPasswordResets, typeof(AdminPasswordResetsPage));
    }
}
