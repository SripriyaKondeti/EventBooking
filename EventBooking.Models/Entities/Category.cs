namespace EventBooking.Models.Entities;

public class Category : AuditableEntity
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    ///Icon used by the category shortcut on the Home screen.
    public string? IconName { get; set; }

    /// Categories are deactivated, never deleted.
    public bool IsActive { get; set; } = true;

    public ICollection<Event> Events { get; set; } = new List<Event>();
}
