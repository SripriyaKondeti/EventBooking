namespace EventBooking.Models.DTOs.Lookups;

public record CategoryDto(int CategoryId, string Name, string? Description, string? IconName);

public record LocationDto(int LocationId, string City, string VenueName, string Address, string? State);
