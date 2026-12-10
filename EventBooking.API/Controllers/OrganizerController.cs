using EventBooking.API.Auth;
using EventBooking.Business.Images;
using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.DTOs.Organizer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>
/// Organizer screens. Organizers and admins only (403 for others). Each event action also
/// checks that the organizer owns the event; admins can manage any event.
/// </summary>
[Route(RoutePrefix + "organizer")]
[Authorize(Roles = Roles.OrganizerOrAdmin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class OrganizerController(IOrganizerService organizer) : ApiControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType<OrganizerDashboardDto>(StatusCodes.Status200OK)]
    public Task<OrganizerDashboardDto> Dashboard(CancellationToken ct) =>
        organizer.GetDashboardAsync(CurrentActor, ct);

    [HttpGet("events")]
    [ProducesResponseType<IReadOnlyList<EventSummaryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<EventSummaryDto>> MyEvents(CancellationToken ct) =>
        organizer.GetMyEventsAsync(CurrentActor, ct);

    /// <summary>Creates an event. Publish = false saves it as a draft.</summary>
    [HttpPost("events")]
    [ProducesResponseType<EventDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<EventDetailsDto>> Create(CreateEventRequest request, CancellationToken ct)
    {
        var created = await organizer.CreateEventAsync(CurrentActor, request, ct);
        return CreatedAtAction(
            nameof(EventsController.GetById), "Events", new { eventId = created.EventId }, created);
    }

    /// <summary>Updates an event. Send the RowVersion from the details; 409 if someone else saved first.</summary>
    [HttpPut("events/{eventId:int}")]
    [ProducesResponseType<EventDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<EventDetailsDto> Update(int eventId, UpdateEventRequest request, CancellationToken ct) =>
        organizer.UpdateEventAsync(eventId, CurrentActor, request, ct);

    /// <summary>Cancels the event and all its bookings; attendees are notified.</summary>
    [HttpPost("events/{eventId:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int eventId, CancelEventRequest request, CancellationToken ct)
    {
        await organizer.CancelEventAsync(eventId, CurrentActor, request, ct);
        return NoContent();
    }

    /// <summary>
    /// Uploads a banner image (multipart/form-data, field "file"; JPEG, PNG or WebP, max 2 MB)
    /// and sets it as the event's BannerImageUrl. Returns the updated event with its new RowVersion.
    /// </summary>
    [HttpPost("events/{eventId:int}/banner")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(EventImageRules.MaxBytes + 64 * 1024)] // the image plus the form's own overhead
    [ProducesResponseType<EventDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<EventDetailsDto> UploadBanner(int eventId, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await organizer.SetBannerAsync(eventId, CurrentActor, stream, file.Length, ct);
    }

    [HttpGet("events/{eventId:int}/stats")]
    [ProducesResponseType<EventStatsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<EventStatsDto> Stats(int eventId, CancellationToken ct) =>
        organizer.GetEventStatsAsync(eventId, CurrentActor, ct);

    [HttpGet("events/{eventId:int}/attendees")]
    [ProducesResponseType<IReadOnlyList<AttendeeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IReadOnlyList<AttendeeDto>> Attendees(int eventId, CancellationToken ct) =>
        organizer.GetAttendeesAsync(eventId, CurrentActor, ct);
}
