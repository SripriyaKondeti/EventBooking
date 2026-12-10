using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>Public event discovery: Home, Explore and Event Details.</summary>
[Route(RoutePrefix + "events")]
[AllowAnonymous]
public sealed class EventsController(IEventService events) : ApiControllerBase
{
    /// <summary>Published, upcoming events with search, filters, sorting and paging.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<EventSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<EventSummaryDto>> Search([FromQuery] EventQueryParameters query, CancellationToken ct) =>
        events.SearchAsync(query, ct);

    /// <summary>
    /// Event details. Drafts are only visible to their organizer and admins (send the JWT);
    /// everyone else gets 404.
    /// </summary>
    [HttpGet("{eventId:int}")]
    [ProducesResponseType<EventDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<EventDetailsDto> GetById(int eventId, CancellationToken ct) =>
        events.GetByIdAsync(eventId, OptionalActor, ct);
}
