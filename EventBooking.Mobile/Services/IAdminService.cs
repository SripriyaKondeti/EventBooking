using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>Admin screens (/admin): users and roles, categories, venues, all events and statistics.</summary>
public interface IAdminService
{
    Task<AdminDashboard> GetDashboardAsync(CancellationToken ct = default);

    Task<IReadOnlyList<AdminUser>> GetUsersAsync(CancellationToken ct = default);
    Task<AdminUser> ChangeRoleAsync(int userId, UserRole role, CancellationToken ct = default);
    Task<AdminUser> SetUserActiveAsync(int userId, bool isActive, CancellationToken ct = default);

    Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken ct = default);
    Task<AdminCategory> CreateCategoryAsync(SaveCategoryRequest request, CancellationToken ct = default);
    Task<AdminCategory> UpdateCategoryAsync(int categoryId, SaveCategoryRequest request, CancellationToken ct = default);
    Task<AdminCategory> SetCategoryActiveAsync(int categoryId, bool isActive, CancellationToken ct = default);

    Task<IReadOnlyList<AdminLocation>> GetLocationsAsync(CancellationToken ct = default);
    Task<AdminLocation> CreateLocationAsync(SaveLocationRequest request, CancellationToken ct = default);
    Task<AdminLocation> UpdateLocationAsync(int locationId, SaveLocationRequest request, CancellationToken ct = default);
    Task<AdminLocation> SetLocationActiveAsync(int locationId, bool isActive, CancellationToken ct = default);

    Task<PagedResult<EventSummary>> GetEventsAsync(AdminEventQuery query, CancellationToken ct = default);
    Task<EventDetails> SetFeaturedAsync(int eventId, bool isFeatured, CancellationToken ct = default);

    /// <summary>Forgot-password requests, pending first. Null status means all.</summary>
    Task<IReadOnlyList<PasswordResetRequestItem>> GetPasswordResetsAsync(PasswordResetStatus? status, CancellationToken ct = default);

    /// <summary>Sets a temporary password; the result holds it, only this once.</summary>
    Task<PasswordResetCompleted> CompletePasswordResetAsync(int requestId, CancellationToken ct = default);

    Task<PasswordResetRequestItem> RejectPasswordResetAsync(int requestId, CancellationToken ct = default);
}
