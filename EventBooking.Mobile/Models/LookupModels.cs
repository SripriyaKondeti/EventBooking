namespace EventBooking.Mobile.Models;

public record EventCategory(int CategoryId, string Name, string? Description, string? IconName);

public record EventLocation(int LocationId, string City, string VenueName, string Address, string? State)
{
    /// Text shown in the venue picker.
    public string DisplayName => $"{VenueName}, {City}";

    /// Street address with the city, unless the address already names it.
    public string FullAddress => AddressText.Join(Address, City);
}

public static class AddressText
{
    public static string Join(string? address, string? city)
    {
        if (string.IsNullOrWhiteSpace(address)) return city ?? string.Empty;
        if (string.IsNullOrWhiteSpace(city) || address.Contains(city, StringComparison.OrdinalIgnoreCase)) return address;
        return $"{address}, {city}";
    }
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages, bool HasNextPage);
