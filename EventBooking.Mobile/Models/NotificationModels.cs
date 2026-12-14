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

/// GET /notifications: one page, newest first, plus the unread count for the badge.
public record NotificationPage(
    IReadOnlyList<AppNotification> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasNextPage,
    int UnreadCount);
