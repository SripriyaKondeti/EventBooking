namespace EventBooking.Mobile.Models;

public record AppNotification(
    int NotificationId,
    NotificationType Type,
    string Title,
    string Message,
    int? EventId,
    int? BookingId,
    bool IsRead,
    DateTime CreatedAt);
