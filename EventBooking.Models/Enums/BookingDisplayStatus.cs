namespace EventBooking.Models.Enums;

/// Not stored. Derived for My Bookings from BookingStatus and the event's EndDateTime.
public enum BookingDisplayStatus
{
    Upcoming,
    Completed,
    Cancelled
}
