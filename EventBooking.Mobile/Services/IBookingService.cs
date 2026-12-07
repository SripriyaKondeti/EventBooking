using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>The signed-in user's bookings (/bookings).</summary>
public interface IBookingService
{
    Task<BookingDetails> CreateAsync(CreateBookingRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<BookingSummary>> GetMyBookingsAsync(CancellationToken ct = default);
    Task<BookingDetails> GetAsync(int bookingId, CancellationToken ct = default);
    Task<BookingDetails> CancelAsync(int bookingId, CancelBookingRequest request, CancellationToken ct = default);
}
