using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>The signed-in user's notifications (any role). Each user sees only their own.</summary>
[Route(RoutePrefix + "notifications")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class NotificationsController(INotificationService notifications) : ApiControllerBase
{
    /// <summary>Newest first, with the unread count for the badge. ?unreadOnly=true for unread only.</summary>
    [HttpGet]
    [ProducesResponseType<NotificationPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<NotificationPage> GetMine([FromQuery] NotificationQueryParameters query, CancellationToken ct) =>
        notifications.GetMineAsync(CurrentActor, query, ct);

    /// <summary>Marks one notification as read. Calling it again is fine.</summary>
    [HttpPost("{notificationId:int}/read")]
    [ProducesResponseType<NotificationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<NotificationDto> MarkRead(int notificationId, CancellationToken ct) =>
        notifications.MarkReadAsync(notificationId, CurrentActor, ct);

    /// <summary>Marks all of the user's notifications as read.</summary>
    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await notifications.MarkAllReadAsync(CurrentActor, ct);
        return NoContent();
    }
}
