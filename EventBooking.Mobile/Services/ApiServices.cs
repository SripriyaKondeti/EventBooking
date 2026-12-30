using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services.Api;

namespace EventBooking.Mobile.Services;

// HTTP implementations of the service interfaces. They only map calls to routes;
// rules and validation live in the API.

public sealed class EventService(IApiClient api) : IEventService
{
    public Task<PagedResult<EventSummary>> GetEventsAsync(EventQuery q, CancellationToken ct = default) =>
        api.GetAsync<PagedResult<EventSummary>>("events" + new QueryString()
            .Add("keyword", q.Keyword).Add("categoryId", q.CategoryId).Add("city", q.City)
            .Add("locationId", q.LocationId).Add("from", q.From).Add("to", q.To)
            .Add("isFeatured", q.IsFeatured).Add("freeOnly", q.FreeOnly ? true : null)
            .Add("sortBy", q.SortBy).Add("descending", q.Descending ? true : null)
            .Add("page", q.Page).Add("pageSize", q.PageSize), ct);

    public Task<EventDetails> GetEventAsync(int eventId, CancellationToken ct = default) =>
        api.GetAsync<EventDetails>($"events/{eventId}", ct);

    public Task<IReadOnlyList<EventCategory>> GetCategoriesAsync(CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<EventCategory>>("lookups/categories", ct);

    public Task<IReadOnlyList<EventLocation>> GetLocationsAsync(CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<EventLocation>>("lookups/locations", ct);
}

public sealed class BookingService(IApiClient api) : IBookingService
{
    public Task<BookingDetails> CreateAsync(CreateBookingRequest request, CancellationToken ct = default) =>
        api.PostAsync<BookingDetails>("bookings", request, ct);

    public Task<IReadOnlyList<BookingSummary>> GetMyBookingsAsync(CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<BookingSummary>>("bookings", ct);

    public Task<BookingDetails> GetAsync(int bookingId, CancellationToken ct = default) =>
        api.GetAsync<BookingDetails>($"bookings/{bookingId}", ct);

    public Task<BookingDetails> CancelAsync(int bookingId, CancelBookingRequest request, CancellationToken ct = default) =>
        api.PostAsync<BookingDetails>($"bookings/{bookingId}/cancel", request, ct);
}

public sealed class OrganizerService(IApiClient api) : IOrganizerService
{
    public Task<OrganizerDashboard> GetDashboardAsync(CancellationToken ct = default) =>
        api.GetAsync<OrganizerDashboard>("organizer/dashboard", ct);

    public Task<IReadOnlyList<EventSummary>> GetMyEventsAsync(CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<EventSummary>>("organizer/events", ct);

    public Task<EventDetails> CreateEventAsync(CreateEventRequest request, CancellationToken ct = default) =>
        api.PostAsync<EventDetails>("organizer/events", request, ct);

    public Task<EventDetails> UpdateEventAsync(int eventId, UpdateEventRequest request, CancellationToken ct = default) =>
        api.PutAsync<EventDetails>($"organizer/events/{eventId}", request, ct);

    public Task CancelEventAsync(int eventId, CancelEventRequest request, CancellationToken ct = default) =>
        api.PostAsync($"organizer/events/{eventId}/cancel", request, ct);

    public Task<EventStats> GetEventStatsAsync(int eventId, CancellationToken ct = default) =>
        api.GetAsync<EventStats>($"organizer/events/{eventId}/stats", ct);

    public Task<IReadOnlyList<Attendee>> GetAttendeesAsync(int eventId, CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<Attendee>>($"organizer/events/{eventId}/attendees", ct);

    public Task<EventDetails> UploadBannerAsync(int eventId, Stream image, string fileName, string contentType, CancellationToken ct = default) =>
        api.UploadAsync<EventDetails>($"organizer/events/{eventId}/banner", image, fileName, contentType, ct);
}

public sealed class NotificationService(IApiClient api) : INotificationService
{
    public Task<NotificationPage> GetAsync(bool unreadOnly, int page, int pageSize, CancellationToken ct = default) =>
        api.GetAsync<NotificationPage>("notifications" + new QueryString()
            .Add("unreadOnly", unreadOnly ? true : null).Add("page", page).Add("pageSize", pageSize), ct);

    public async Task<int> GetUnreadCountAsync(CancellationToken ct = default) =>
        (await GetAsync(unreadOnly: true, page: 1, pageSize: 1, ct)).UnreadCount;

    public Task<AppNotification> MarkReadAsync(int notificationId, CancellationToken ct = default) =>
        api.PostAsync<AppNotification>($"notifications/{notificationId}/read", null, ct);

    public Task MarkAllReadAsync(CancellationToken ct = default) =>
        api.PostAsync("notifications/read-all", null, ct);
}

public sealed class AdminService(IApiClient api) : IAdminService
{
    public Task<AdminDashboard> GetDashboardAsync(CancellationToken ct = default) =>
        api.GetAsync<AdminDashboard>("admin/dashboard", ct);

    public Task<IReadOnlyList<AdminUser>> GetUsersAsync(CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<AdminUser>>("admin/users", ct);

    public Task<AdminUser> ChangeRoleAsync(int userId, UserRole role, CancellationToken ct = default) =>
        api.PutAsync<AdminUser>($"admin/users/{userId}/role", new ChangeUserRoleRequest(role), ct);

    public Task<AdminUser> SetUserActiveAsync(int userId, bool isActive, CancellationToken ct = default) =>
        api.PutAsync<AdminUser>($"admin/users/{userId}/status", new SetUserStatusRequest(isActive), ct);

    public Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<AdminCategory>>("admin/categories", ct);

    public Task<AdminCategory> CreateCategoryAsync(SaveCategoryRequest request, CancellationToken ct = default) =>
        api.PostAsync<AdminCategory>("admin/categories", request, ct);

    public Task<AdminCategory> UpdateCategoryAsync(int categoryId, SaveCategoryRequest request, CancellationToken ct = default) =>
        api.PutAsync<AdminCategory>($"admin/categories/{categoryId}", request, ct);

    public Task<AdminCategory> SetCategoryActiveAsync(int categoryId, bool isActive, CancellationToken ct = default) =>
        api.PutAsync<AdminCategory>($"admin/categories/{categoryId}/status", new SetActiveRequest(isActive), ct);

    public Task<IReadOnlyList<AdminLocation>> GetLocationsAsync(CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<AdminLocation>>("admin/locations", ct);

    public Task<AdminLocation> CreateLocationAsync(SaveLocationRequest request, CancellationToken ct = default) =>
        api.PostAsync<AdminLocation>("admin/locations", request, ct);

    public Task<AdminLocation> UpdateLocationAsync(int locationId, SaveLocationRequest request, CancellationToken ct = default) =>
        api.PutAsync<AdminLocation>($"admin/locations/{locationId}", request, ct);

    public Task<AdminLocation> SetLocationActiveAsync(int locationId, bool isActive, CancellationToken ct = default) =>
        api.PutAsync<AdminLocation>($"admin/locations/{locationId}/status", new SetActiveRequest(isActive), ct);

    public Task<PagedResult<EventSummary>> GetEventsAsync(AdminEventQuery q, CancellationToken ct = default) =>
        api.GetAsync<PagedResult<EventSummary>>("admin/events" + new QueryString()
            .Add("keyword", q.Keyword).Add("status", q.Status).Add("locationId", q.LocationId)
            .Add("startDateFrom", q.StartDateFrom).Add("startDateTo", q.StartDateTo)
            .Add("minSeats", q.MinSeats).Add("maxSeats", q.MaxSeats)
            .Add("page", q.Page).Add("pageSize", q.PageSize)
            .Add("sortBy", q.SortBy).Add("descending", q.SortBy is null ? null : q.Descending), ct);

    public Task<EventDetails> SetFeaturedAsync(int eventId, bool isFeatured, CancellationToken ct = default) =>
        api.PutAsync<EventDetails>($"admin/events/{eventId}/featured", new SetFeaturedRequest(isFeatured), ct);

    public Task<IReadOnlyList<PasswordResetRequestItem>> GetPasswordResetsAsync(PasswordResetStatus? status, CancellationToken ct = default) =>
        api.GetAsync<IReadOnlyList<PasswordResetRequestItem>>("admin/password-resets" + new QueryString().Add("status", status), ct);

    public Task<PasswordResetCompleted> CompletePasswordResetAsync(int requestId, CancellationToken ct = default) =>
        api.PostAsync<PasswordResetCompleted>($"admin/password-resets/{requestId}/complete", null, ct);

    public Task<PasswordResetRequestItem> RejectPasswordResetAsync(int requestId, CancellationToken ct = default) =>
        api.PostAsync<PasswordResetRequestItem>($"admin/password-resets/{requestId}/reject", null, ct);
}
