namespace EventBooking.Mobile.Services;

/// <summary>Shell route names. Top-level pages are declared in AppShell.xaml; pushed pages are registered in AppShell.xaml.cs.</summary>
public static class AppRoutes
{
    // Top-level (tabs / flyout)
    public const string Home = "home";
    public const string Explore = "explore";
    public const string MyBookings = "mybookings";
    public const string OrganizerDashboard = "organizer";

    // Auth
    public const string Login = "login";
    public const string Register = "register";

    // Pushed pages
    public const string EventDetails = "eventdetails";
    public const string Booking = "booking";
    public const string BookingConfirmation = "bookingconfirmation";
    public const string BookingDetails = "bookingdetails";
    public const string EventEditor = "eventeditor";
    public const string Attendees = "attendees";
}

/// <summary>Keys of the navigation parameters passed between pages.</summary>
public static class NavParams
{
    public const string EventId = "eventId";
    public const string Event = "event";
    public const string BookingId = "bookingId";
    public const string Booking = "booking";
}
