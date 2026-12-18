using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Images;
using EventBooking.Business.Interfaces;
using EventBooking.Business.Mapping;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.DTOs.Organizer;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.Extensions.Logging;

namespace EventBooking.Business.Services;

public sealed class OrganizerService(
    IEventRepository events,
    IBookingRepository bookings,
    ILookupRepository lookups,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    IEventImageStore images,
    TimeProvider time,
    ILogger<OrganizerService> logger) : IOrganizerService
{
    private const int DashboardUpcomingCount = 5;

    public async Task<OrganizerDashboardDto> GetDashboardAsync(Actor actor, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var myEvents = await events.GetByOrganizerAsync(actor.UserId, ct);
        var totals = await bookings.GetOrganizerTotalsAsync(actor.UserId, ct);

        var upcoming = myEvents
            .Where(e => e.Status == EventStatus.Published && e.StartDateTime > now)
            .OrderBy(e => e.StartDateTime)
            .ToList();

        return new OrganizerDashboardDto(
            TotalEvents: myEvents.Count,
            PublishedEvents: myEvents.Count(e => e.Status == EventStatus.Published),
            DraftEvents: myEvents.Count(e => e.Status == EventStatus.Draft),
            UpcomingEvents: upcoming.Count,
            TotalBookings: totals.Bookings,
            TotalSeatsBooked: totals.Seats,
            TotalRevenue: totals.Revenue,
            UpcomingEventList: upcoming.Take(DashboardUpcomingCount).Select(e => e.ToSummaryDto(now)).ToList(),
            TotalAvailableSeats: upcoming.Sum(e => e.AvailableSeats()),
            CategoryStats: (await bookings.GetCategoryStatsAsync(actor.UserId, ct)).Select(s => s.ToDto()).ToList());
    }

    public async Task<IReadOnlyList<EventSummaryDto>> GetMyEventsAsync(Actor actor, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        return (await events.GetByOrganizerAsync(actor.UserId, ct)).Select(e => e.ToSummaryDto(now)).ToList();
    }

    public async Task<EventDetailsDto> CreateEventAsync(Actor actor, CreateEventRequest request, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        await ValidateEventAsync(request, now, ct);

        var ev = new Event
        {
            OrganizerId = actor.UserId,
            Status = request.Publish ? EventStatus.Published : EventStatus.Draft,
            BookedSeats = 0,
        };
        Apply(request, ev);

        events.Add(ev);
        await unitOfWork.SaveChangesAsync(ct);

        return await LoadDetailsAsync(ev.EventId, now, ct);
    }

    public async Task<EventDetailsDto> UpdateEventAsync(
        int eventId, Actor actor, UpdateEventRequest request, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var ev = await GetManagedEventForUpdateAsync(eventId, actor, ct);

        if (ev.Status == EventStatus.Cancelled)
            throw new ConflictException("A cancelled event can't be edited.");
        if (ev.StartDateTime <= now)
            throw new ConflictException("The event has already started, so it can't be edited.");

        await ValidateEventAsync(request, now, ct, ev.CategoryId, ev.LocationId);

        // CK_Events_BookedSeats would also reject this; checking here gives a clear message.
        if (request.Capacity < ev.BookedSeats)
            throw new BusinessRuleException(
                $"Capacity can't be lower than the {ev.BookedSeats} seats already booked.");
        if (!request.Publish && ev.BookedSeats > 0)
            throw new ConflictException("An event with bookings can't be moved back to draft. Cancel it instead.");

        // Attendees are told when something that affects their plans changes.
        var notifyAttendees = ev.Status == EventStatus.Published && ev.BookedSeats > 0 &&
                              (ev.StartDateTime != AsUtc(request.StartDateTime) ||
                               ev.EndDateTime != AsUtc(request.EndDateTime) ||
                               ev.LocationId != request.LocationId);

        var oldBanner = ev.BannerImageUrl;
        events.SetOriginalRowVersion(ev, ParseRowVersion(request.RowVersion));
        Apply(request, ev);
        ev.Status = request.Publish ? EventStatus.Published : EventStatus.Draft;

        if (notifyAttendees)
        {
            var userIds = await bookings.GetConfirmedUserIdsAsync(eventId, ct);
            notifications.AddRange(userIds.Select(userId => new Notification
            {
                UserId = userId,
                Type = NotificationType.EventUpdated,
                Title = "Event updated",
                Message = $"The date, time or venue of \"{ev.Title}\" has changed. Please check the event details.",
                EventId = ev.EventId,
                CreatedAt = now,
            }));
        }

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            throw new ConflictException("This event was changed by someone else (or seats were booked). Refresh and try again.");
        }

        // An uploaded banner that was removed or replaced by a link is no longer needed.
        if (oldBanner != ev.BannerImageUrl)
            images.DeleteIfOwned(oldBanner);

        return await LoadDetailsAsync(eventId, now, ct);
    }

    public async Task<EventDetailsDto> SetBannerAsync(
        int eventId, Actor actor, Stream image, long length, CancellationToken ct = default)
    {
        if (length <= 0)
            throw new BusinessRuleException("Choose an image to upload.");
        if (length > EventImageRules.MaxBytes)
            throw new BusinessRuleException($"The image must be {EventImageRules.MaxBytes / (1024 * 1024)} MB or smaller.");

        var bytes = await ReadAtMostAsync(image, EventImageRules.MaxBytes, ct);
        var extension = EventImageRules.DetectExtension(bytes)
                        ?? throw new BusinessRuleException("Only JPEG, PNG or WebP images can be uploaded.");

        var now = time.GetUtcNow().UtcDateTime;
        var ev = await GetManagedEventForUpdateAsync(eventId, actor, ct);
        if (ev.Status == EventStatus.Cancelled)
            throw new ConflictException("A cancelled event can't be edited.");
        if (ev.StartDateTime <= now)
            throw new ConflictException("The event has already started, so it can't be edited.");

        var oldBanner = ev.BannerImageUrl;
        var newBanner = await images.SaveAsync(bytes, extension, ct);
        ev.BannerImageUrl = newBanner;

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            images.DeleteIfOwned(newBanner);
            throw new ConflictException("This event was changed by someone else. Refresh and try again.");
        }
        catch
        {
            images.DeleteIfOwned(newBanner);
            throw;
        }

        images.DeleteIfOwned(oldBanner);
        return await LoadDetailsAsync(eventId, now, ct);
    }

    public async Task CancelEventAsync(int eventId, Actor actor, CancelEventRequest request, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var reason = request.Reason.Trim();
        if (reason.Length < 5)
            throw new BusinessRuleException("Please give a cancellation reason of at least 5 characters.");

        var ev = await GetManagedEventForUpdateAsync(eventId, actor, ct);

        if (ev.Status == EventStatus.Cancelled)
            throw new ConflictException("This event is already cancelled.");
        if (ev.IsCompleted(now))
            throw new ConflictException("This event has already ended.");

        ev.Status = EventStatus.Cancelled;
        ev.CancelledAt = now;
        ev.CancellationReason = reason;

        // Every confirmed booking is cancelled with the event and its seats released.
        var confirmed = await bookings.GetConfirmedForUpdateByEventAsync(eventId, ct);
        foreach (var booking in confirmed)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = now;
            booking.CancelledByUserId = actor.UserId;
            booking.CancellationReason = "Event cancelled by the organizer.";
        }
        ev.BookedSeats = 0;

        notifications.AddRange(confirmed.Select(b => new Notification
        {
            UserId = b.UserId,
            Type = NotificationType.EventCancelled,
            Title = "Event cancelled",
            Message = $"\"{ev.Title}\" has been cancelled. Reason: {reason}",
            EventId = ev.EventId,
            BookingId = b.BookingId,
            CreatedAt = now,
        }));

        // One SaveChanges = one transaction. If someone booked in the meantime, the event's
        // rowversion changed and the save fails instead of leaving a booking behind.
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            throw new ConflictException("Bookings changed while cancelling. Refresh and try again.");
        }

        logger.LogInformation("Event {EventId} cancelled by user {UserId}, with {BookingCount} booking(s)",
            eventId, actor.UserId, confirmed.Count);
    }

    public async Task<EventStatsDto> GetEventStatsAsync(int eventId, Actor actor, CancellationToken ct = default)
    {
        var ev = await GetManagedEventAsync(eventId, actor, ct);
        var all = await bookings.GetByEventAsync(eventId, ct);
        var confirmed = all.Where(b => b.Status == BookingStatus.Confirmed).ToList();

        return new EventStatsDto(
            ev.EventId,
            ev.Title,
            ev.Capacity,
            ev.BookedSeats,
            ev.AvailableSeats(),
            ConfirmedBookings: confirmed.Count,
            CancelledBookings: all.Count - confirmed.Count,
            Revenue: confirmed.Sum(b => b.BookingDetail.TotalAmount));
    }

    public async Task<IReadOnlyList<AttendeeDto>> GetAttendeesAsync(int eventId, Actor actor, CancellationToken ct = default)
    {
        var ev = await GetManagedEventAsync(eventId, actor, ct);
        var now = time.GetUtcNow().UtcDateTime;
        return (await bookings.GetByEventAsync(eventId, ct)).Select(b => b.ToAttendeeDto(ev, now)).ToList();
    }

    // ---------- helpers ----------

    /// <summary>Reads the whole stream, but never more than <paramref name="max"/> bytes (the length header can lie).</summary>
    private static async Task<byte[]> ReadAtMostAsync(Stream stream, int max, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > max)
                throw new BusinessRuleException($"The image must be {max / (1024 * 1024)} MB or smaller.");
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    private async Task<Event> GetManagedEventAsync(int eventId, Actor actor, CancellationToken ct)
    {
        var ev = await events.GetDetailsAsync(eventId, ct) ?? throw new NotFoundException("Event not found.");
        return actor.CanManage(ev) ? ev : throw new ForbiddenException("You can only manage your own events.");
    }

    private async Task<Event> GetManagedEventForUpdateAsync(int eventId, Actor actor, CancellationToken ct)
    {
        var ev = await events.GetForUpdateAsync(eventId, ct) ?? throw new NotFoundException("Event not found.");
        return actor.CanManage(ev) ? ev : throw new ForbiddenException("You can only manage your own events.");
    }

    private async Task<EventDetailsDto> LoadDetailsAsync(int eventId, DateTime now, CancellationToken ct)
    {
        var saved = await events.GetDetailsAsync(eventId, ct) ?? throw new NotFoundException("Event not found.");
        return saved.ToDetailsDto(now);
    }

    /// <summary>Rules that DataAnnotations can't check: time-dependent dates and active lookups.</summary>
    /// <remarks>
    /// <paramref name="currentCategoryId"/>/<paramref name="currentLocationId"/>: when editing, the event's
    /// own category and venue stay allowed even if an admin has deactivated them since.
    /// </remarks>
    private async Task ValidateEventAsync(
        CreateEventRequest request, DateTime now, CancellationToken ct,
        int? currentCategoryId = null, int? currentLocationId = null)
    {
        var start = AsUtc(request.StartDateTime);
        var end = AsUtc(request.EndDateTime);

        if (start <= now)
            throw new BusinessRuleException("The event must start in the future.");
        if (end <= start)
            throw new BusinessRuleException("End date and time must be after the start.");
        if (request.CategoryId != currentCategoryId && !await lookups.IsActiveCategoryAsync(request.CategoryId, ct))
            throw new BusinessRuleException("Choose a valid category.");
        if (request.LocationId != currentLocationId && !await lookups.IsActiveLocationAsync(request.LocationId, ct))
            throw new BusinessRuleException("Choose a valid venue.");
    }

    private static void Apply(CreateEventRequest request, Event ev)
    {
        ev.Title = request.Title.Trim();
        ev.Description = request.Description.Trim();
        ev.BannerImageUrl = string.IsNullOrWhiteSpace(request.BannerImageUrl) ? null : request.BannerImageUrl.Trim();
        ev.CategoryId = request.CategoryId;
        ev.LocationId = request.LocationId;
        ev.StartDateTime = AsUtc(request.StartDateTime);
        ev.EndDateTime = AsUtc(request.EndDateTime);
        ev.Capacity = request.Capacity;
        ev.Fee = request.Fee;
    }

    /// <summary>The API contract says dates are UTC; JSON without a "Z" arrives as Unspecified.</summary>
    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    private static byte[] ParseRowVersion(string rowVersion)
    {
        try
        {
            return Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw new BusinessRuleException("Invalid row version. Reload the event and try again.");
        }
    }
}
