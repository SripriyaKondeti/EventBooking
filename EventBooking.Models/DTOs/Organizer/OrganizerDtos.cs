using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Organizer;

/// Organizer Dashboard screen.
public record OrganizerDashboardDto(
    int TotalEvents,
    int PublishedEvents,
    int DraftEvents,
    int UpcomingEvents,
    int TotalBookings,
    int TotalSeatsBooked,
    decimal TotalRevenue,
    IReadOnlyList<EventSummaryDto> UpcomingEventList,
    // Seats still free across the organizer's upcoming published events.
    int TotalAvailableSeats,
    IReadOnlyList<CategoryBookingStatsDto> CategoryStats);

/// Bookings per category, for the dashboard charts. Counts confirmed bookings only.
public record CategoryBookingStatsDto(
    int CategoryId,
    string CategoryName,
    int Events,
    int ConfirmedBookings,
    int SeatsBooked,
    decimal Revenue);

/// Header of the Attendees screen.
public record EventStatsDto(
    int EventId,
    string Title,
    int Capacity,
    int BookedSeats,
    int AvailableSeats,
    int ConfirmedBookings,
    int CancelledBookings,
    decimal Revenue);

/// <summary>Row in the Attendees screen.</summary>
/// <param name="CanCancel">
/// The booking is confirmed and the event has not started, so it can still be cancelled.
/// Only the booking's owner or an admin may actually cancel it.
/// </param>
public record AttendeeDto(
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
