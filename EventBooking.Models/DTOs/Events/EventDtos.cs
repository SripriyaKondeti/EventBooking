using System.ComponentModel.DataAnnotations;
using EventBooking.Models.DTOs.Lookups;
using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Events;

public enum EventSortBy
{
    StartDate,
    Popularity,
    Fee
}

/// Query string for GET /events (Explore screen: search, filters, sort, paging).
public class EventQueryParameters
{
    [StringLength(100)]
    public string? Keyword { get; set; }

    public int? CategoryId { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    public int? LocationId { get; set; }

    /// UTC. Events starting on or after this time.
    public DateTime? From { get; set; }

    /// UTC. Events starting on or before this time.
    public DateTime? To { get; set; }

    public bool? IsFeatured { get; set; }

    public bool FreeOnly { get; set; }

    public EventSortBy SortBy { get; set; } = EventSortBy.StartDate;

    public bool Descending { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 50)]
    public int PageSize { get; set; } = 20;
}

/// Card shown in event lists (Home, Explore, Organizer "My events").
public record EventSummaryDto(
    int EventId,
    string Title,
    string? BannerImageUrl,
    string CategoryName,
    string City,
    string VenueName,
    DateTime StartDateTime,
    DateTime EndDateTime,
    decimal Fee,
    int Capacity,
    int AvailableSeats,
    EventStatus Status,
    bool IsFeatured,
    bool IsCompleted);

/// Event Details screen.
public record EventDetailsDto(
    int EventId,
    string Title,
    string Description,
    string? BannerImageUrl,
    CategoryDto Category,
    LocationDto Location,
    int OrganizerId,
    string OrganizerName,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int Capacity,
    int BookedSeats,
    int AvailableSeats,
    decimal Fee,
    EventStatus Status,
    bool IsFeatured,
    bool IsCompleted,
    // True when the event is published, not started and has seats left.
    bool IsBookable,
    string? CancellationReason,
    // Base64 rowversion; send it back on update so concurrent edits are detected.
    string RowVersion);

/// Body for POST /organizer/events.
public record CreateEventRequest : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 3)]
    public string Title { get; init; } = string.Empty;

    [Required, StringLength(4000, MinimumLength = 10)]
    public string Description { get; init; } = string.Empty;

    [Url, StringLength(500)]
    public string? BannerImageUrl { get; init; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }

    [Range(1, int.MaxValue)]
    public int LocationId { get; init; }

    /// UTC.
    public DateTime StartDateTime { get; init; }

    /// UTC.
    public DateTime EndDateTime { get; init; }

    [Range(1, 100_000)]
    public int Capacity { get; init; }

    [Range(typeof(decimal), "0", "99999999.99")]
    public decimal Fee { get; init; }

    /// False saves the event as a Draft.
    public bool Publish { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDateTime <= StartDateTime)
        {
            yield return new ValidationResult(
                "End date and time must be after the start.",
                [nameof(EndDateTime)]);
        }
    }
}

/// Body for PUT /organizer/events/{id}.
public record UpdateEventRequest : CreateEventRequest
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

/// Body for POST /organizer/events/{id}/cancel.
public record CancelEventRequest
{
    [Required, StringLength(500, MinimumLength = 5)]
    public string Reason { get; init; } = string.Empty;
}
