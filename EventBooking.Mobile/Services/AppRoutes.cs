namespace EventBooking.Mobile.Services;

/// <summary>Shell route names. Top-level pages are declared in AppShell.xaml; pushed pages are registered in AppShell.xaml.cs.</summary>
public static class AppRoutes
{
    // Top-level (tabs / flyout)
    public const string Home = "home";
    public const string Explore = "explore";
    public const string MyBookings = "mybookings";
    public const string OrganizerDashboard = "organizer";
    public const string AdminDashboard = "admin";

    // Auth
    public const string Login = "login";
    public const string Register = "register";

    // Pushed pages
    public const string Profile = "profile";
    public const string Settings = "settings";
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
}

/// <summary>Keys of the navigation parameters passed between pages.</summary>
public static class NavParams
{
    public const string EventId = "eventId";
    public const string Event = "event";
    public const string BookingId = "bookingId";
    public const string Booking = "booking";
    public const string CategoryId = "categoryId";

    /// <summary>A message for the next page to show (for example "session expired" on Login).</summary>
    public const string Message = "message";
}
