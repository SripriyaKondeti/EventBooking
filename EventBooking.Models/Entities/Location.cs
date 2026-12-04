namespace EventBooking.Models.Entities;

/// A predefined venue in a city. (City, VenueName) is unique.
public class Location : AuditableEntity
{
    public int LocationId { get; set; }
    public string City { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? State { get; set; }

    /// Locations are deactivated, never deleted.
    public bool IsActive { get; set; } = true;

    public ICollection<Event> Events { get; set; } = new List<Event>();
}
