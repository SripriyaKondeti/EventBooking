namespace EventBooking.Mobile.Models;

public record OrganizerDashboard(
    int TotalEvents,
    int PublishedEvents,
    int DraftEvents,
    int UpcomingEvents,
    int TotalBookings,
    int TotalSeatsBooked,
    decimal TotalRevenue,
    IReadOnlyList<EventSummary> UpcomingEventList,
    int TotalAvailableSeats,
    IReadOnlyList<CategoryBookingStats> CategoryStats);

/// Bookings per category (organizer and admin dashboards).
public record CategoryBookingStats(
    int CategoryId,
    string CategoryName,
    int Events,
    int ConfirmedBookings,
    int SeatsBooked,
    decimal Revenue);

public record EventStats(
    int EventId,
    string Title,
    int Capacity,
    int BookedSeats,
    int AvailableSeats,
    int ConfirmedBookings,
    int CancelledBookings,
    decimal Revenue)
{
    /// 0..1, for a ProgressBar.
    public double FillRate => Capacity == 0 ? 0 : (double)BookedSeats / Capacity;
}

public record Attendee(
    int BookingId,
    string BookingReference,
    string FullName,
    string Email,
    string? PhoneNumber,
    int SeatCount,
    decimal TotalAmount,
    BookingStatus Status,
    DateTime BookedAt,
    bool CanCancel);
