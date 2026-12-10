using System.ComponentModel.DataAnnotations;
using EventBooking.Models.DTOs.Common;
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

/// Query string for GET /notifications.
public class NotificationQueryParameters
{
    /// True = only unread notifications.
    public bool UnreadOnly { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 50)]
    public int PageSize { get; set; } = 20;
}

/// One page of notifications, newest first, plus the unread count for the bell badge.
public record NotificationPage(
    IReadOnlyList<NotificationDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int UnreadCount) : PagedResult<NotificationDto>(Items, Page, PageSize, TotalCount);
