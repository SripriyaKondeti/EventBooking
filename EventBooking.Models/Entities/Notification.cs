using EventBooking.Models.Enums;

namespace EventBooking.Models.Entities;

public class Notification
{
    public int NotificationId { get; set; }

    /// The recipient of the notification.
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public int? EventId { get; set; }
    public Event? Event { get; set; }

    public int? BookingId { get; set; }
    public Booking? Booking { get; set; }

    public bool IsRead { get; set; }

    /// UTC. Set if and only if IsRead is true.
    public DateTime? ReadAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
