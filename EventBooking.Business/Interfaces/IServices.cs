using EventBooking.Business.Auth;
using EventBooking.Business.Common;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.DTOs.Lookups;
using EventBooking.Models.DTOs.Notifications;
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

    /// <summary>
    /// Stores an uploaded banner image (JPEG, PNG or WebP, at most <see cref="Images.EventImageRules.MaxBytes"/>)
    /// and sets it as the event's banner. The previous uploaded banner is deleted.
    /// </summary>
    Task<EventDetailsDto> SetBannerAsync(int eventId, Actor actor, Stream image, long length, CancellationToken ct = default);
}

/// <summary>Registration, login and the access/refresh token lifecycle.</summary>
public interface IAuthService
{
    /// <summary>Creates a User-role account and signs it in. Conflict if the email is taken.</summary>
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>Unauthorized for a wrong email or password; Forbidden for a deactivated account.</summary>
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);

    /// <summary>
    /// Exchanges a refresh token for a new access token and a new refresh token (rotation).
    /// Reusing an already rotated token revokes all of the user's tokens.
    /// </summary>
    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default);

    /// <summary>Revokes the refresh token. Succeeds silently if it is unknown or already revoked.</summary>
    Task LogoutAsync(RefreshTokenRequest request, CancellationToken ct = default);

    Task<UserDto> GetProfileAsync(Actor actor, CancellationToken ct = default);

    /// <summary>Changes the name and phone number of the signed-in user.</summary>
    Task<UserDto> UpdateProfileAsync(Actor actor, UpdateProfileRequest request, CancellationToken ct = default);

    /// <summary>
    /// Checks the current password and sets the new one. Signs the user out on every device
    /// (all refresh tokens revoked) and returns fresh tokens for this device.
    /// </summary>
    Task<AuthResponse> ChangePasswordAsync(Actor actor, ChangePasswordRequest request, CancellationToken ct = default);
}

/// <summary>User management for admins.</summary>
public interface IAdminService
{
    Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(Actor actor, CancellationToken ct = default);
    Task<AdminUserDto> ChangeRoleAsync(int userId, Actor actor, ChangeUserRoleRequest request, CancellationToken ct = default);
    Task<AdminUserDto> SetStatusAsync(int userId, Actor actor, SetUserStatusRequest request, CancellationToken ct = default);

    /// <summary>
    /// Creates the first admin account at startup if no admin exists yet.
    /// Returns true if an account was created.
    /// </summary>
    Task<bool> EnsureAdminAccountAsync(AdminAccountOptions options, CancellationToken ct = default);
}

/// <summary>
/// Forgot password. Anyone can send a request; an administrator completes it with a temporary password
/// (there is no email service) or rejects it.
/// </summary>
public interface IPasswordResetService
{
    /// <summary>Records a request for an active account and notifies the admins. Does nothing, silently, for unknown emails.</summary>
    Task RequestAsync(ForgotPasswordRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<PasswordResetRequestDto>> GetRequestsAsync(Actor actor, PasswordResetQueryParameters query, CancellationToken ct = default);

    /// <summary>Sets a new temporary password, signs the user out everywhere and returns the password once.</summary>
    Task<PasswordResetCompletedDto> CompleteAsync(int requestId, Actor actor, CancellationToken ct = default);

    Task<PasswordResetRequestDto> RejectAsync(int requestId, Actor actor, CancellationToken ct = default);
}

/// <summary>Admin maintenance of categories, locations and events, and the system dashboard. Admins only.</summary>
public interface IAdminCatalogService
{
    Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(Actor actor, CancellationToken ct = default);
    Task<AdminCategoryDto> CreateCategoryAsync(Actor actor, SaveCategoryRequest request, CancellationToken ct = default);
    Task<AdminCategoryDto> UpdateCategoryAsync(int categoryId, Actor actor, SaveCategoryRequest request, CancellationToken ct = default);
    Task<AdminCategoryDto> SetCategoryActiveAsync(int categoryId, Actor actor, SetActiveRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<AdminLocationDto>> GetLocationsAsync(Actor actor, CancellationToken ct = default);
    Task<AdminLocationDto> CreateLocationAsync(Actor actor, SaveLocationRequest request, CancellationToken ct = default);
    Task<AdminLocationDto> UpdateLocationAsync(int locationId, Actor actor, SaveLocationRequest request, CancellationToken ct = default);
    Task<AdminLocationDto> SetLocationActiveAsync(int locationId, Actor actor, SetActiveRequest request, CancellationToken ct = default);

    /// <summary>Every event, any status, newest start first.</summary>
    Task<PagedResult<EventSummaryDto>> GetEventsAsync(Actor actor, AdminEventQueryParameters query, CancellationToken ct = default);

    /// <summary>Featuring needs a published event that hasn't ended (409 otherwise); un-featuring always works.</summary>
    Task<EventDetailsDto> SetFeaturedAsync(int eventId, Actor actor, SetFeaturedRequest request, CancellationToken ct = default);

    Task<AdminDashboardDto> GetDashboardAsync(Actor actor, CancellationToken ct = default);
}

/// <summary>The signed-in user's notifications (bell icon).</summary>
public interface INotificationService
{
    Task<NotificationPage> GetMineAsync(Actor actor, NotificationQueryParameters query, CancellationToken ct = default);

    /// <summary>Marks one notification as read. 404 if it doesn't exist or isn't the caller's. Safe to repeat.</summary>
    Task<NotificationDto> MarkReadAsync(int notificationId, Actor actor, CancellationToken ct = default);

    /// <summary>Marks all the caller's notifications as read. Returns how many changed.</summary>
    Task<int> MarkAllReadAsync(Actor actor, CancellationToken ct = default);
}

/// <summary>Creates booking references in the format EB-yyMMdd-XXXXXX.</summary>
public interface IBookingReferenceGenerator
{
    string Generate(DateTime utcNow);
}
