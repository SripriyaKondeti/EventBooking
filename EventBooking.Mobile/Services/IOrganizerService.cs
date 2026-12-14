using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>Organizer screens (/organizer): dashboard, event editor and attendees.</summary>
public interface IOrganizerService
{
    Task<OrganizerDashboard> GetDashboardAsync(CancellationToken ct = default);
    Task<IReadOnlyList<EventSummary>> GetMyEventsAsync(CancellationToken ct = default);
    Task<EventDetails> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default);
    Task<EventDetails> UpdateEventAsync(int eventId, UpdateEventRequest request, CancellationToken ct = default);
    Task CancelEventAsync(int eventId, CancelEventRequest request, CancellationToken ct = default);
    Task<EventStats> GetEventStatsAsync(int eventId, CancellationToken ct = default);
    Task<IReadOnlyList<Attendee>> GetAttendeesAsync(int eventId, CancellationToken ct = default);

    /// <summary>Uploads a JPEG, PNG or WebP (max 2 MB) as the event banner. Returns the updated event.</summary>
    Task<EventDetails> UploadBannerAsync(int eventId, Stream image, string fileName, string contentType, CancellationToken ct = default);
}
