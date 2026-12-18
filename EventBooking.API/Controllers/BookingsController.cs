using EventBooking.API.Auth;
using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>
/// Booking seats, My Bookings and cancellation. Only User (attendee) accounts can book.
/// Ownership is checked by the service: users see and cancel only their own bookings,
/// organizers can view bookings for their events, admins can do everything.
/// </summary>
[Route(RoutePrefix + "bookings")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class BookingsController(IBookingService bookings) : ApiControllerBase
{
    /// <summary>
    /// Books seats. User accounts only (403 for organizers and admins).
    /// 409 if sold out, not enough seats, already booked, started or cancelled.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.User)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<BookingDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingDetailsDto>> Create(CreateBookingRequest request, CancellationToken ct)
    {
        var booking = await bookings.CreateAsync(CurrentActor, request, ct);
        return CreatedAtAction(nameof(GetById), new { bookingId = booking.BookingId }, booking);
    }

    /// <summary>The signed-in user's bookings (My Bookings screen).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BookingSummaryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<BookingSummaryDto>> GetMine(CancellationToken ct) =>
        bookings.GetMyBookingsAsync(CurrentActor, ct);

    [HttpGet("{bookingId:int}")]
    [ProducesResponseType<BookingDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<BookingDetailsDto> GetById(int bookingId, CancellationToken ct) =>
        bookings.GetByIdAsync(bookingId, CurrentActor, ct);

    /// <summary>
    /// Cancels the booking and frees its seats. Only before the event starts.
    /// The booking's owner or an admin may cancel; when an admin cancels, the owner is notified.
    /// </summary>
    [HttpPost("{bookingId:int}/cancel")]
    [ProducesResponseType<BookingDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<BookingDetailsDto> Cancel(int bookingId, CancelBookingRequest? request, CancellationToken ct) =>
        bookings.CancelAsync(bookingId, CurrentActor, request ?? new CancelBookingRequest(), ct);
}
