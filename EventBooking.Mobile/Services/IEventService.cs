using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>Public event browsing and lookups (GET /events, /lookups).</summary>
public interface IEventService
{
    Task<PagedResult<EventSummary>> GetEventsAsync(EventQuery query, CancellationToken ct = default);
    Task<EventDetails> GetEventAsync(int eventId, CancellationToken ct = default);
    Task<IReadOnlyList<EventCategory>> GetCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<EventLocation>> GetLocationsAsync(CancellationToken ct = default);
}
