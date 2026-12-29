using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>Shell route names. Top-level pages are declared in AppShell.xaml; pushed pages are registered in AppShell.xaml.cs.</summary>
public static class AppRoutes
{
    // Top-level (tabs / flyout)
    public const string Home = "home";
    public const string Explore = "explore";
    public const string MyBookings = "mybookings";
    public const string OrganizerDashboard = "organizer";
    public const string MyEvents = "myevents";
    public const string AdminDashboard = "admin";

    /// <summary>Each role has its own home tab: admins the admin dashboard, organizers their dashboard, users Home.</summary>
    public static string HomeFor(UserRole? role) => "//" + role switch
    {
        UserRole.Admin => AdminDashboard,
        UserRole.Organizer => OrganizerDashboard,
        _ => Home,
    };

    // Auth
    public const string Login = "login";
    public const string Register = "register";
    public const string ForgotPassword = "forgotpassword";

    // Pushed pages
    public const string Profile = "profile";
    public const string EventDetails = "eventdetails";
    public const string Booking = "booking";
    public const string BookingConfirmation = "bookingconfirmation";
    public const string BookingDetails = "bookingdetails";
    public const string EventEditor = "eventeditor";
    public const string Attendees = "attendees";
    public const string Notifications = "notifications";
    public const string ChangePassword = "changepassword";
    public const string AdminUsers = "adminusers";
    public const string AdminCategories = "admincategories";
    public const string AdminLocations = "adminlocations";
    public const string AdminEvents = "adminevents";
    public const string AdminPasswordResets = "adminpasswordresets";
}

/// <summary>Keys of the navigation parameters passed between pages.</summary>
public static class NavParams
{
    public const string EventId = "eventId";
    public const string Event = "event";
    public const string BookingId = "bookingId";
    public const string Booking = "booking";
    public const string CategoryId = "categoryId";

    /// <summary>The My Bookings tab to open (BookingDisplayStatus).</summary>
    public const string BookingTab = "bookingTab";
    public const string Email = "email";

    /// <summary>A message for the next page to show (for example "session expired" on Login).</summary>
    public const string Message = "message";
}
