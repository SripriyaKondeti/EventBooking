using System.ComponentModel.DataAnnotations;
using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Bookings;

/// Body for POST /bookings. The user comes from the JWT, never from the body.
public record CreateBookingRequest
{
    [Range(1, int.MaxValue)]
    public int EventId { get; init; }

    [Range(1, 10)]
    public int SeatCount { get; init; } = 1;
}

/// Body for POST /bookings/{id}/cancel.
public record CancelBookingRequest
{
    [StringLength(500)]
    public string? Reason { get; init; }
}

/// Row in My Bookings.
public record BookingSummaryDto(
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

/// Booking Details and Booking Confirmation screens.
public record BookingDetailsDto(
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
    // True while the booking is confirmed and the event has not started.
    bool CanCancel);
