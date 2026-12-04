namespace EventBooking.Models.Entities;

/// Audit columns shared by Users, Categories, Locations, Events and Bookings.
public abstract class AuditableEntity
{
    public DateTime CreatedAt { get; set; }
    public int? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int? UpdatedBy { get; set; }
}
