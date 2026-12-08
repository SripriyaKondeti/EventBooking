using EventBooking.Data.Context;
using EventBooking.Models.Entities;

namespace EventBooking.Data.Repositories;

public interface INotificationRepository
{
    /// <summary>Queues notifications; they are written by the next IUnitOfWork.SaveChangesAsync.</summary>
    void AddRange(IEnumerable<Notification> notifications);
}

public sealed class NotificationRepository(AppDbContext context) : INotificationRepository
{
    public void AddRange(IEnumerable<Notification> notifications) => context.Notifications.AddRange(notifications);
}
