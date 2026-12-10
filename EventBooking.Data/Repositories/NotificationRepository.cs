using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public interface INotificationRepository
{
    /// <summary>Queues notifications; they are written by the next IUnitOfWork.SaveChangesAsync.</summary>
    void AddRange(IEnumerable<Notification> notifications);

    /// <summary>One page of a user's notifications, newest first (no tracking), and the total matching count.</summary>
    Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPageForUserAsync(
        int userId, bool unreadOnly, int skip, int take, CancellationToken ct = default);

    Task<int> CountUnreadAsync(int userId, CancellationToken ct = default);

    /// <summary>Tracked, so it can be marked as read.</summary>
    Task<Notification?> GetForUpdateAsync(int notificationId, CancellationToken ct = default);

    /// <summary>Marks every unread notification of the user as read in one UPDATE. Returns how many changed.</summary>
    Task<int> MarkAllReadAsync(int userId, DateTime readAt, CancellationToken ct = default);
}

public sealed class NotificationRepository(AppDbContext context) : INotificationRepository
{
    public void AddRange(IEnumerable<Notification> notifications) => context.Notifications.AddRange(notifications);

    public async Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPageForUserAsync(
        int userId, bool unreadOnly, int skip, int take, CancellationToken ct = default)
    {
        var query = context.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        if (unreadOnly)
            query = query.Where(n => !n.IsRead);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.NotificationId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<int> CountUnreadAsync(int userId, CancellationToken ct = default) =>
        context.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    public Task<Notification?> GetForUpdateAsync(int notificationId, CancellationToken ct = default) =>
        context.Notifications.SingleOrDefaultAsync(n => n.NotificationId == notificationId, ct);

    public Task<int> MarkAllReadAsync(int userId, DateTime readAt, CancellationToken ct = default) =>
        context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, readAt), ct);
}
