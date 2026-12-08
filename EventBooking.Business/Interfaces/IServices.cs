using EventBooking.Business.Common;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.DTOs.Lookups;
using EventBooking.Models.DTOs.Organizer;

namespace EventBooking.Business.Interfaces;

/// <summary>Categories and venues for pickers and filters.</summary>
public interface ILookupService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LocationDto>> GetLocationsAsync(CancellationToken ct = default);
}

/// <summary>Public event discovery (Home, Explore, Event Details).</summary>
public interface IEventService
{
    Task<PagedResult<EventSummaryDto>> SearchAsync(EventQueryParameters query, CancellationToken ct = default);

    /// <summary>
    /// Drafts are visible only to their organizer and admins; for anyone else they are "not found".
    /// <paramref name="viewer"/> is null for anonymous callers.
    /// </summary>
    Task<EventDetailsDto> GetByIdAsync(int eventId, Actor? viewer, CancellationToken ct = default);
}

/// <summary>Booking seats, My Bookings and cancellation.</summary>
public interface IBookingService
{
    Task<BookingDetailsDto> CreateAsync(Actor actor, CreateBookingRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<BookingSummaryDto>> GetMyBookingsAsync(Actor actor, CancellationToken ct = default);

    /// <summary>Visible to the booking's owner, the event's organizer and admins.</summary>
    Task<BookingDetailsDto> GetByIdAsync(int bookingId, Actor actor, CancellationToken ct = default);

    /// <summary>Only the booking's owner or an admin, and only before the event starts.</summary>
    Task<BookingDetailsDto> CancelAsync(int bookingId, Actor actor, CancelBookingRequest request, CancellationToken ct = default);
}

/// <summary>Organizer screens. Every method checks that the actor owns the event (admins pass).</summary>
public interface IOrganizerService
{
    Task<OrganizerDashboardDto> GetDashboardAsync(Actor actor, CancellationToken ct = default);
    Task<IReadOnlyList<EventSummaryDto>> GetMyEventsAsync(Actor actor, CancellationToken ct = default);
    Task<EventDetailsDto> CreateEventAsync(Actor actor, CreateEventRequest request, CancellationToken ct = default);
    Task<EventDetailsDto> UpdateEventAsync(int eventId, Actor actor, UpdateEventRequest request, CancellationToken ct = default);
    Task CancelEventAsync(int eventId, Actor actor, CancelEventRequest request, CancellationToken ct = default);
    Task<EventStatsDto> GetEventStatsAsync(int eventId, Actor actor, CancellationToken ct = default);
    Task<IReadOnlyList<AttendeeDto>> GetAttendeesAsync(int eventId, Actor actor, CancellationToken ct = default);
}

/// <summary>Creates booking references in the format EB-yyMMdd-XXXXXX.</summary>
public interface IBookingReferenceGenerator
{
    string Generate(DateTime utcNow);
}
