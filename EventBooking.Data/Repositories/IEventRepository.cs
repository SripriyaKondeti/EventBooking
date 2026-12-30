using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;

namespace EventBooking.Data.Repositories;

public interface IEventRepository
{
    /// <summary>
    /// Public event discovery: published events that have not ended, filtered, sorted and paged.
    /// Category and Location are included. Read-only (not tracked).
    /// </summary>
    Task<(IReadOnlyList<Event> Items, int TotalCount)> SearchAsync(
        EventQueryParameters query, DateTime utcNow, CancellationToken ct = default);

    /// <summary>
    /// Admin event list: every event (drafts, cancelled and past ones too), optionally filtered by
    /// keyword and status, sorted by the given column (default: newest start first).
    /// Category and Location are included. Read-only.
    /// </summary>
    Task<(IReadOnlyList<Event> Items, int TotalCount)> SearchAllAsync(
        string? keyword, EventStatus? status, int? locationId, DateTime? startDateFrom, DateTime? startDateTo,
        int? minSeats, int? maxSeats, int skip, int take,
        AdminEventSortBy sortBy = AdminEventSortBy.Date, bool descending = true, CancellationToken ct = default);

    /// <summary>One event with Category, Location and Organizer, read-only. Null if it doesn't exist.</summary>
    Task<Event?> GetDetailsAsync(int eventId, CancellationToken ct = default);

    /// <summary>One event with Category and Location, tracked so changes are saved. Null if it doesn't exist.</summary>
    Task<Event?> GetForUpdateAsync(int eventId, CancellationToken ct = default);

    /// <summary>All events owned by an organizer (any status), with Category and Location, soonest first.</summary>
    Task<IReadOnlyList<Event>> GetByOrganizerAsync(int organizerId, CancellationToken ct = default);

    void Add(Event entity);

    /// <summary>
    /// Tells EF which rowversion the client last saw, so saving fails with
    /// <see cref="Exceptions.ConcurrencyConflictException"/> if someone changed the event since.
    /// </summary>
    void SetOriginalRowVersion(Event entity, byte[] rowVersion);

    /// <summary>
    /// Atomically adds <paramref name="seats"/> to BookedSeats, but only if the event is published,
    /// has not started and has room. Returns false if any condition failed (nothing is changed).
    /// This single conditional UPDATE is what prevents overbooking under concurrent requests.
    /// </summary>
    Task<bool> TryReserveSeatsAsync(int eventId, int seats, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Atomically gives back <paramref name="seats"/> (after a cancellation). Returns false if the count would go negative.</summary>
    Task<bool> ReleaseSeatsAsync(int eventId, int seats, DateTime utcNow, CancellationToken ct = default);
}
