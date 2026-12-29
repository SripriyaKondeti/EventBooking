using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Business.Mapping;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.Extensions.Logging;

namespace EventBooking.Business.Services;

public sealed class BookingService(
    IEventRepository events,
    IBookingRepository bookings,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    IBookingReferenceGenerator referenceGenerator,
    TimeProvider time,
    ILogger<BookingService> logger) : IBookingService
{
    /// Matches CK_BookingDetails_Seats.
    public const int MaxSeatsPerBooking = 10;

    private const int MaxReferenceAttempts = 5;
    private const string ActiveBookingIndex = "UX_Bookings_User_Event_Active";

    public async Task<BookingDetailsDto> CreateAsync(Actor actor, CreateBookingRequest request, CancellationToken ct = default)
    {
        // Organizers and admins run events; only attendee (User) accounts book seats.
        if (actor.Role != UserRole.User)
            throw new ForbiddenException("Only attendee accounts can book seats. Organizer and admin accounts can't book events.");
        if (request.SeatCount is < 1 or > MaxSeatsPerBooking)
            throw new BusinessRuleException($"You can book between 1 and {MaxSeatsPerBooking} seats.");

        var now = time.GetUtcNow().UtcDateTime;

        // Everything below runs in one transaction: if any step fails, the seats are given back.
        var created = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            if (await bookings.HasActiveBookingAsync(actor.UserId, request.EventId, token))
                throw new ConflictException("You already have a booking for this event.");

            // 1. Take the seats. One conditional UPDATE checks status, start time and capacity at once.
            if (!await events.TryReserveSeatsAsync(request.EventId, request.SeatCount, now, token))
                throw await ExplainWhyNotBookableAsync(request.EventId, now, token);

            var ev = await events.GetDetailsAsync(request.EventId, token)
                     ?? throw new NotFoundException("Event not found.");

            // 2. Insert the booking, its detail and the confirmation notification.
            var booking = new Booking
            {
                BookingReference = await GenerateUniqueReferenceAsync(now, token),
                UserId = actor.UserId,
                EventId = ev.EventId,
                Status = BookingStatus.Confirmed,
                BookedAt = now,
                BookingDetail = new BookingDetail
                {
                    SeatCount = request.SeatCount,
                    UnitPrice = ev.Fee, // copied so later fee changes don't alter this booking
                    CreatedAt = now,
                },
            };
            bookings.Add(booking);

            notifications.AddRange([new Notification
            {
                UserId = actor.UserId,
                Type = NotificationType.BookingConfirmed,
                Title = "Booking confirmed",
                Message = $"Your booking {booking.BookingReference} for \"{ev.Title}\" is confirmed ({Seats(request.SeatCount)}).",
                EventId = ev.EventId,
                Booking = booking,
                CreatedAt = now,
            }]);

            try
            {
                await unitOfWork.SaveChangesAsync(token);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName == ActiveBookingIndex)
            {
                // Two requests from the same user at the same moment: the filtered unique index caught it.
                throw new ConflictException("You already have a booking for this event.");
            }

            return booking.ToDetailsDto(ev, now);
        }, ct);

        // Logged after the commit, so a rolled-back booking never appears as created.
        logger.LogInformation(
            "Booking {BookingReference} created: user {UserId}, event {EventId}, {SeatCount} seat(s)",
            created.BookingReference, actor.UserId, request.EventId, request.SeatCount);
        return created;
    }

    public async Task<IReadOnlyList<BookingSummaryDto>> GetMyBookingsAsync(Actor actor, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var list = await bookings.GetByUserAsync(actor.UserId, ct);
        return list.Select(b => b.ToSummaryDto(now)).ToList();
    }

    public async Task<BookingDetailsDto> GetByIdAsync(int bookingId, Actor actor, CancellationToken ct = default)
    {
        var booking = await bookings.GetDetailsAsync(bookingId, ct)
                      ?? throw new NotFoundException("Booking not found.");

        // The owner, the event's organizer and admins may view it.
        if (!actor.Owns(booking) && !actor.CanManage(booking.Event))
            throw new ForbiddenException("You can only view your own bookings.");

        return booking.ToDetailsDto(time.GetUtcNow().UtcDateTime);
    }

    public async Task<BookingDetailsDto> CancelAsync(
        int bookingId, Actor actor, CancelBookingRequest request, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;

        var cancelled = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var booking = await bookings.GetForUpdateAsync(bookingId, token)
                          ?? throw new NotFoundException("Booking not found.");

            if (!actor.Owns(booking))
                throw new ForbiddenException("You can only cancel your own bookings.");
            if (booking.Status == BookingStatus.Cancelled)
                throw new ConflictException("This booking is already cancelled.");
            if (booking.Event.StartDateTime <= now)
                throw new ConflictException("The event has already started, so this booking can no longer be cancelled.");

            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = now;
            booking.CancelledByUserId = actor.UserId;
            booking.CancellationReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

            notifications.AddRange([new Notification
            {
                UserId = booking.UserId,
                Type = NotificationType.BookingCancelled,
                Title = "Booking cancelled",
                Message = booking.UserId == actor.UserId
                    ? $"Your booking {booking.BookingReference} for \"{booking.Event.Title}\" was cancelled."
                    : $"Your booking {booking.BookingReference} for \"{booking.Event.Title}\" was cancelled by an administrator.",
                EventId = booking.EventId,
                BookingId = booking.BookingId,
                CreatedAt = now,
            }]);

            // Save first: the rowversion check stops a second, simultaneous cancel
            // before it can release the same seats twice.
            try
            {
                await unitOfWork.SaveChangesAsync(token);
            }
            catch (ConcurrencyConflictException)
            {
                throw new ConflictException("This booking was changed by someone else. Refresh and try again.");
            }

            if (!await events.ReleaseSeatsAsync(booking.EventId, booking.BookingDetail.SeatCount, now, token))
                throw new InvalidOperationException(
                    $"Event {booking.EventId} has fewer booked seats than booking {booking.BookingId} holds.");

            return booking.ToDetailsDto(now);
        }, ct);

        logger.LogInformation("Booking {BookingReference} cancelled by user {UserId}",
            cancelled.BookingReference, actor.UserId);
        return cancelled;
    }

    /// <summary>The reservation UPDATE matched no row; load the event to tell the user why.</summary>
    private async Task<BusinessException> ExplainWhyNotBookableAsync(int eventId, DateTime now, CancellationToken ct)
    {
        var ev = await events.GetDetailsAsync(eventId, ct);

        if (ev is null || ev.Status == EventStatus.Draft)
            return new NotFoundException("Event not found.");
        if (ev.Status == EventStatus.Cancelled)
            return new ConflictException("This event has been cancelled.");
        if (ev.StartDateTime <= now)
            return new ConflictException("This event has already started, so bookings are closed.");

        var left = ev.AvailableSeats();
        return new ConflictException(left <= 0
            ? "This event is sold out."
            : $"Not enough seats left. Only {Seats(left)} available.");
    }

    private static string Seats(int count) => count == 1 ? "1 seat" : $"{count} seats";

    private async Task<string> GenerateUniqueReferenceAsync(DateTime now, CancellationToken ct)
    {
        for (var attempt = 0; attempt < MaxReferenceAttempts; attempt++)
        {
            var reference = referenceGenerator.Generate(now);
            if (!await bookings.ReferenceExistsAsync(reference, ct))
                return reference;
        }

        throw new InvalidOperationException("Could not generate a unique booking reference.");
    }
}
