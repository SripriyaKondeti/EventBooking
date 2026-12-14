using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>The signed-in user's in-app notifications (/notifications).</summary>
public interface INotificationService
{
    Task<NotificationPage> GetAsync(bool unreadOnly, int page, int pageSize, CancellationToken ct = default);
    Task<int> GetUnreadCountAsync(CancellationToken ct = default);
    Task<AppNotification> MarkReadAsync(int notificationId, CancellationToken ct = default);
    Task MarkAllReadAsync(CancellationToken ct = default);
}
