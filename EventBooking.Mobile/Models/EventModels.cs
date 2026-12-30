namespace EventBooking.Mobile.Models;

/// Filters for the Explore screen; the service turns it into the GET /events query string.
public record EventQuery
{
    public string? Keyword { get; init; }
    public int? CategoryId { get; init; }
    public string? City { get; init; }
    public int? LocationId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public bool? IsFeatured { get; init; }
    public bool FreeOnly { get; init; }
    public EventSortBy SortBy { get; init; } = EventSortBy.StartDate;
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// Event card in lists. Dates are UTC.
public record EventSummary(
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
    bool IsCompleted)
{
    public bool IsFree => Fee == 0;
    public bool IsSoldOut => AvailableSeats <= 0;
    public int BookedSeats => Capacity - AvailableSeats;

    /// <summary>Share of the seats that is booked, 0 to 1, for the bar on the organizer dashboard.</summary>
    public double BookedFraction => Capacity > 0 ? (double)BookedSeats / Capacity : 0;

    /// <summary>The booked share as text: "45%", or "&lt;1%" when a few seats out of many are booked.</summary>
    public string BookedPercentText => BookedFraction is > 0 and < 0.01 ? "<1%" : $"{Math.Round(BookedFraction * 100):0}%";

    /// <summary>For short cards: says something only when seats are few or gone, otherwise null.</summary>
    public string? SeatsNote => IsSoldOut ? "Sold Out" : AvailableSeats <= 10 ? $"Only {AvailableSeats} Left" : null;

    /// <summary>Status column of the admin events table: Draft, Published, Ended or Cancelled.</summary>
    public string StatusText => Status switch
    {
        EventStatus.Cancelled => "Cancelled",
        EventStatus.Draft => "Draft",
        _ when IsCompleted => "Ended",
        _ => "Published",
    };

    /// <summary>Colour for <see cref="StatusText"/>; null (grey) once a published event has ended.</summary>
    public EventStatus? StatusTone => Status == EventStatus.Published && IsCompleted ? null : Status;
}

/// Event Details screen. Dates are UTC.
public record EventDetails(
    int EventId,
    string Title,
    string Description,
    string? BannerImageUrl,
    EventCategory Category,
    EventLocation Location,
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
    bool IsBookable,
    string? CancellationReason,
    string RowVersion)
{
    public bool IsFree => Fee == 0;
    public bool IsSoldOut => AvailableSeats <= 0;
    public bool IsCancelled => Status == EventStatus.Cancelled;
}

/// Body for creating an event. Dates are UTC.
public record CreateEventRequest(
    string Title,
    string Description,
    string? BannerImageUrl,
    int CategoryId,
    int LocationId,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int Capacity,
    decimal Fee,
    bool Publish);

/// Body for updating an event. RowVersion comes from EventDetails.
public record UpdateEventRequest(
    string Title,
    string Description,
    string? BannerImageUrl,
    int CategoryId,
    int LocationId,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int Capacity,
    decimal Fee,
    bool Publish,
    string RowVersion);

public record CancelEventRequest(string Reason);
