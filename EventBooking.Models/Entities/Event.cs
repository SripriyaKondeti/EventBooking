using EventBooking.Models.Enums;

namespace EventBooking.Models.Entities;

public class Event : AuditableEntity
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? BannerImageUrl { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int LocationId { get; set; }
    public Location Location { get; set; } = null!;

    /// Owner of the event (Users.UserId).
    public int OrganizerId { get; set; }
    public User Organizer { get; set; } = null!;

    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }

    public int Capacity { get; set; }

    /// Seats held by confirmed bookings.
    public int BookedSeats { get; set; }

    public decimal Fee { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;
    public bool IsFeatured { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAt { get; set; }

    /// Concurrency token (SQL Server rowversion).
    public byte[] RowVersion { get; set; } = [];

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
