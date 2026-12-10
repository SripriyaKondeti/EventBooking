using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Notifications;
using EventBooking.Models.Entities;

namespace EventBooking.Business.Services;

/// <summary>
/// Reading notifications. They are created by the booking and organizer services
/// (booking confirmed/cancelled, event updated/cancelled). Everyone sees only their own.
/// </summary>
public sealed class NotificationService(
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    TimeProvider time) : INotificationService
{
    public async Task<NotificationPage> GetMineAsync(
        Actor actor, NotificationQueryParameters query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var (items, total) = await notifications.GetPageForUserAsync(
            actor.UserId, query.UnreadOnly, (page - 1) * pageSize, pageSize, ct);
        var unread = query.UnreadOnly ? total : await notifications.CountUnreadAsync(actor.UserId, ct);

        return new NotificationPage(items.Select(ToDto).ToList(), page, pageSize, total, unread);
    }

    public async Task<NotificationDto> MarkReadAsync(int notificationId, Actor actor, CancellationToken ct = default)
    {
        var notification = await notifications.GetForUpdateAsync(notificationId, ct);

        // Someone else's notification is reported as missing, so ids can't be probed.
        if (notification is null || notification.UserId != actor.UserId)
            throw new NotFoundException("Notification not found.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = time.GetUtcNow().UtcDateTime;
            await unitOfWork.SaveChangesAsync(ct);
        }

        return ToDto(notification);
    }

    public Task<int> MarkAllReadAsync(Actor actor, CancellationToken ct = default) =>
        notifications.MarkAllReadAsync(actor.UserId, time.GetUtcNow().UtcDateTime, ct);

    internal static NotificationDto ToDto(Notification n) =>
        new(n.NotificationId, n.Type, n.Title, n.Message, n.EventId, n.BookingId, n.IsRead, n.CreatedAt);
}
