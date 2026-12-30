using System.ComponentModel.DataAnnotations;
using EventBooking.Models.DTOs.Organizer;
using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Admin;

/// Row in the admin category list (inactive ones included).
public record AdminCategoryDto(
    int CategoryId,
    string Name,
    string? Description,
    string? IconName,
    bool IsActive,
    int EventCount);

/// Body for POST /admin/categories and PUT /admin/categories/{id}.
public record SaveCategoryRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; init; }

    /// Icon key used by the Home screen's category shortcuts (for example "music").
    [StringLength(50)]
    public string? IconName { get; init; }
}

/// Row in the admin location list (inactive ones included).
public record AdminLocationDto(
    int LocationId,
    string City,
    string VenueName,
    string Address,
    string? State,
    bool IsActive,
    int EventCount);

/// Body for POST /admin/locations and PUT /admin/locations/{id}.
public record SaveLocationRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string City { get; init; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string VenueName { get; init; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 2)]
    public string Address { get; init; } = string.Empty;

    [StringLength(100)]
    public string? State { get; init; }
}

/// Body for PUT /admin/categories/{id}/status and /admin/locations/{id}/status.
/// Inactive categories and venues are hidden from pickers and can't be chosen for new events;
/// events that already use them keep them.
public record SetActiveRequest
{
    [Required]
    public bool? IsActive { get; init; }
}

/// Column the admin events table is sorted by.
public enum AdminEventSortBy
{
    Date,
    Title,
    Venue,
    Booked,
    Status
}

/// Query string for GET /admin/events: every event, any status. Newest start first unless SortBy is given.
public class AdminEventQueryParameters : IValidatableObject
{
    [StringLength(100)]
    public string? Keyword { get; set; }

    public EventStatus? Status { get; set; }

    [Range(1, int.MaxValue)]
    public int? LocationId { get; set; }

    public DateTime? StartDateFrom { get; set; }
    public DateTime? StartDateTo { get; set; }

    [Range(1, int.MaxValue)]
    public int? MinSeats { get; set; }

    [Range(1, int.MaxValue)]
    public int? MaxSeats { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 50)]
    public int PageSize { get; set; } = 20;

    public AdminEventSortBy SortBy { get; set; } = AdminEventSortBy.Date;

    /// <summary>Defaults to true, so the default order stays newest start first.</summary>
    public bool Descending { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDateFrom is { } from && StartDateTo is { } to && from.Date > to.Date)
            yield return new ValidationResult("Start date must be on or before the end date.", [nameof(StartDateFrom), nameof(StartDateTo)]);
        if (MinSeats is { } min && MaxSeats is { } max && min > max)
            yield return new ValidationResult("Minimum seats can't exceed maximum seats.", [nameof(MinSeats), nameof(MaxSeats)]);
    }
}

/// Body for PUT /admin/events/{id}/featured.
public record SetFeaturedRequest
{
    [Required]
    public bool? IsFeatured { get; init; }
}

/// Admin dashboard: totals across the whole system. Bookings, seats and revenue count confirmed bookings only.
public record AdminDashboardDto(
    int TotalUsers,
    int ActiveUsers,
    int Organizers,
    int TotalEvents,
    int PublishedEvents,
    int DraftEvents,
    int CancelledEvents,
    int UpcomingEvents,
    int TotalBookings,
    int TotalSeatsBooked,
    decimal TotalRevenue,
    IReadOnlyList<CategoryBookingStatsDto> CategoryStats);
