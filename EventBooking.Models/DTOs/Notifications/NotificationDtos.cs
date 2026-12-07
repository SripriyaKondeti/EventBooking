using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Notifications;

public record NotificationDto(
    int NotificationId,
    NotificationType Type,
    string Title,
    string Message,
    int? EventId,
    int? BookingId,
    bool IsRead,
    DateTime CreatedAt);
