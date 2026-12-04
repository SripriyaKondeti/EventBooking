using EventBooking.Models.Enums;

namespace EventBooking.Models.Entities;

public class Booking : AuditableEntity
{
    public int BookingId { get; set; }

    /// Unique. Format EB-yyMMdd-XXXXXX.
    public string BookingReference { get; set; } = string.Empty;

    /// Owner of the booking.
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    public DateTime BookedAt { get; set; }

    /// UTC. Set if and only if Status is Cancelled.
    public DateTime? CancelledAt { get; set; }

    /// The owner or an admin who cancelled the booking.
    public int? CancelledByUserId { get; set; }
    public User? CancelledByUser { get; set; }

    public string? CancellationReason { get; set; }

    /// Concurrency token (SQL Server rowversion).
    public byte[] RowVersion { get; set; } = [];

    /// Seat count and price (1 : 1).
    public BookingDetail BookingDetail { get; set; } = null!;

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
