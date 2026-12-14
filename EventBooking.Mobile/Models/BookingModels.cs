namespace EventBooking.Mobile.Models;

public record CreateBookingRequest(int EventId, int SeatCount);

public record CancelBookingRequest(string? Reason);

/// Row in My Bookings. Dates are UTC.
public record BookingSummary(
    int BookingId,
    string BookingReference,
    int EventId,
    string EventTitle,
    string? BannerImageUrl,
    string City,
    string VenueName,
    DateTime StartDateTime,
    int SeatCount,
    decimal TotalAmount,
    BookingStatus Status,
    BookingDisplayStatus DisplayStatus);

/// Booking Details and Booking Confirmation screens. Dates are UTC.
public record BookingDetails(
    int BookingId,
    string BookingReference,
    int EventId,
    string EventTitle,
    string? BannerImageUrl,
    string City,
    string VenueName,
    string Address,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int SeatCount,
    decimal UnitPrice,
    decimal TotalAmount,
    BookingStatus Status,
    BookingDisplayStatus DisplayStatus,
    DateTime BookedAt,
    DateTime? CancelledAt,
    string? CancellationReason,
    bool CanCancel)
{
    /// Venue, street address and city, without repeating the city.
    public string FullAddress => $"{VenueName}, {AddressText.Join(Address, City)}";
}
