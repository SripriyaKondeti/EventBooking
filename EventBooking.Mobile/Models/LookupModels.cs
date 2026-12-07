namespace EventBooking.Mobile.Models;

public record EventCategory(int CategoryId, string Name, string? Description, string? IconName);

public record EventLocation(int LocationId, string City, string VenueName, string Address, string? State)
{
    /// Text shown in the venue picker.
    public string DisplayName => $"{VenueName}, {City}";
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages, bool HasNextPage);
