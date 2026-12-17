using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using EventBooking.Mobile.Views;

namespace EventBooking.Mobile;

public partial class AppShell : Shell
{
    public AppShell(AppShellViewModel viewModel)
    {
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

    /// <summary>Pages pushed on top of the tabs.</summary>
    private static void RegisterRoutes()
    {
        Routing.RegisterRoute(AppRoutes.Register, typeof(RegisterPage));
        Routing.RegisterRoute(AppRoutes.EventDetails, typeof(EventDetailsPage));
        Routing.RegisterRoute(AppRoutes.Booking, typeof(BookingPage));
        Routing.RegisterRoute(AppRoutes.BookingConfirmation, typeof(BookingConfirmationPage));
        Routing.RegisterRoute(AppRoutes.BookingDetails, typeof(BookingDetailsPage));
        Routing.RegisterRoute(AppRoutes.EventEditor, typeof(EventEditorPage));
        Routing.RegisterRoute(AppRoutes.Attendees, typeof(AttendeesPage));
        Routing.RegisterRoute(AppRoutes.Profile, typeof(ProfilePage));
        Routing.RegisterRoute(AppRoutes.Settings, typeof(SettingsPage));
        Routing.RegisterRoute(AppRoutes.Notifications, typeof(NotificationsPage));
        Routing.RegisterRoute(AppRoutes.ChangePassword, typeof(ChangePasswordPage));
        Routing.RegisterRoute(AppRoutes.AdminUsers, typeof(AdminUsersPage));
        Routing.RegisterRoute(AppRoutes.AdminCategories, typeof(AdminCategoriesPage));
        Routing.RegisterRoute(AppRoutes.AdminLocations, typeof(AdminLocationsPage));
        Routing.RegisterRoute(AppRoutes.AdminEvents, typeof(AdminEventsPage));
    }
}
