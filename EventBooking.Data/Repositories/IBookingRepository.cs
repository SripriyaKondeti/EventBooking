using EventBooking.Models.Entities;

namespace EventBooking.Data.Repositories;

/// <summary>Confirmed-booking totals across all of an organizer's events.</summary>
public sealed record OrganizerBookingTotals(int Bookings, int Seats, decimal Revenue);

/// <summary>Per-category numbers: events in the category, and confirmed bookings, seats and revenue.</summary>
public sealed record CategoryBookingStats(
    int CategoryId, string CategoryName, int Events, int ConfirmedBookings, int SeatsBooked, decimal Revenue);

public interface IBookingRepository
{
    /// <summary>One booking with Event (and its Location) and BookingDetail, read-only.</summary>
    Task<Booking?> GetDetailsAsync(int bookingId, CancellationToken ct = default);

    /// <summary>One booking with Event (and its Location) and BookingDetail, tracked so changes are saved.</summary>
    Task<Booking?> GetForUpdateAsync(int bookingId, CancellationToken ct = default);

    /// <summary>All bookings of a user (any status) with Event, Location and BookingDetail, most recent event first.</summary>
    Task<IReadOnlyList<Booking>> GetByUserAsync(int userId, CancellationToken ct = default);

    /// <summary>All bookings for an event (any status) with User and BookingDetail, for the attendee list.</summary>
    Task<IReadOnlyList<Booking>> GetByEventAsync(int eventId, CancellationToken ct = default);

    /// <summary>Confirmed bookings for an event, tracked, with BookingDetail. Used when the event is cancelled.</summary>
    Task<IReadOnlyList<Booking>> GetConfirmedForUpdateByEventAsync(int eventId, CancellationToken ct = default);

    /// <summary>Ids of users holding a confirmed booking for the event (for update notifications).</summary>
    Task<IReadOnlyList<int>> GetConfirmedUserIdsAsync(int eventId, CancellationToken ct = default);

    Task<bool> HasActiveBookingAsync(int userId, int eventId, CancellationToken ct = default);

    Task<bool> ReferenceExistsAsync(string bookingReference, CancellationToken ct = default);

    Task<OrganizerBookingTotals> GetOrganizerTotalsAsync(int organizerId, CancellationToken ct = default);

    /// <summary>
    /// Booking statistics per category, for one organizer's events or (null) all events.
    /// Only categories with at least one event are returned, most seats booked first.
    /// </summary>
    Task<IReadOnlyList<CategoryBookingStats>> GetCategoryStatsAsync(int? organizerId, CancellationToken ct = default);

    void Add(Booking booking);
}
