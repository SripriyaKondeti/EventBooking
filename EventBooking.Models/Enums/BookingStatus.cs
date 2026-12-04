namespace EventBooking.Models.Enums;

/// <summary>
/// Stored booking state (tinyint).
/// "Upcoming" and "Completed" in My Bookings are derived from the event dates.
/// </summary>
public enum BookingStatus : byte
{
    Confirmed = 1,
    Cancelled = 2
}
