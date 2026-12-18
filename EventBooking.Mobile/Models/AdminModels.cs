namespace EventBooking.Mobile.Models;

// Admin screens. Mirror the API's DTOs in EventBooking.Models/DTOs/Admin.

public record AdminUser(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    UserRole Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

public record ChangeUserRoleRequest(UserRole Role);

public record SetUserStatusRequest(bool IsActive);

public record AdminCategory(int CategoryId, string Name, string? Description, string? IconName, bool IsActive, int EventCount);

public record SaveCategoryRequest(string Name, string? Description, string? IconName);

public record AdminLocation(int LocationId, string City, string VenueName, string Address, string? State, bool IsActive, int EventCount)
{
    public string DisplayName => $"{VenueName}, {City}";
}

public record SaveLocationRequest(string City, string VenueName, string Address, string? State);

public record SetActiveRequest(bool IsActive);

public record SetFeaturedRequest(bool IsFeatured);

/// Filters for GET /admin/events.
public record AdminEventQuery
{
    public string? Keyword { get; init; }
    public EventStatus? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public record AdminDashboard(
    int TotalUsers,
    int ActiveUsers,
    int Organizers,
    int TotalEvents,
    int PublishedEvents,
    int UpcomingEvents,
    int TotalBookings,
    int TotalSeatsBooked,
    decimal TotalRevenue,
    IReadOnlyList<CategoryBookingStats> CategoryStats);

/// Row in Admin > Password resets. Dates are UTC.
public record PasswordResetRequestItem(
    int PasswordResetRequestId,
    int UserId,
    string FullName,
    string Email,
    bool IsUserActive,
    PasswordResetStatus Status,
    DateTime RequestedAt,
    DateTime? ResolvedAt,
    string? ResolvedByName)
{
    public bool IsPending => Status == PasswordResetStatus.Pending;
}

/// The temporary password is returned only this once.
public record PasswordResetCompleted(PasswordResetRequestItem Request, string TemporaryPassword);
