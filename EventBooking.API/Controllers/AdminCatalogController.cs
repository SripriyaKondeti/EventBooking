using EventBooking.API.Auth;
using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>
/// Admin maintenance of event categories, venues and event records, plus the system dashboard. Admins only.
/// Categories and venues are never deleted: deactivating hides them from pickers and new events.
/// </summary>
[Route(RoutePrefix + "admin")]
[Authorize(Roles = Roles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminCatalogController(IAdminCatalogService catalog) : ApiControllerBase
{
    /// <summary>System-wide totals and bookings per category.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType<AdminDashboardDto>(StatusCodes.Status200OK)]
    public Task<AdminDashboardDto> Dashboard(CancellationToken ct) => catalog.GetDashboardAsync(CurrentActor, ct);

    // ---------- Categories ----------

    /// <summary>All categories, inactive ones included, with how many events use each.</summary>
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<AdminCategoryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<AdminCategoryDto>> Categories(CancellationToken ct) =>
        catalog.GetCategoriesAsync(CurrentActor, ct);

    [HttpPost("categories")]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminCategoryDto>> CreateCategory(SaveCategoryRequest request, CancellationToken ct)
    {
        var created = await catalog.CreateCategoryAsync(CurrentActor, request, ct);
        return CreatedAtAction(nameof(Categories), null, created);
    }

    [HttpPut("categories/{categoryId:int}")]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<AdminCategoryDto> UpdateCategory(int categoryId, SaveCategoryRequest request, CancellationToken ct) =>
        catalog.UpdateCategoryAsync(categoryId, CurrentActor, request, ct);

    /// <summary>Activates or deactivates a category. Events that already use it keep it.</summary>
    [HttpPut("categories/{categoryId:int}/status")]
    [ProducesResponseType<AdminCategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminCategoryDto> SetCategoryStatus(int categoryId, SetActiveRequest request, CancellationToken ct) =>
        catalog.SetCategoryActiveAsync(categoryId, CurrentActor, request, ct);

    // ---------- Locations ----------

    /// <summary>All venues, inactive ones included, with how many events use each.</summary>
    [HttpGet("locations")]
    [ProducesResponseType<IReadOnlyList<AdminLocationDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<AdminLocationDto>> Locations(CancellationToken ct) =>
        catalog.GetLocationsAsync(CurrentActor, ct);

    [HttpPost("locations")]
    [ProducesResponseType<AdminLocationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminLocationDto>> CreateLocation(SaveLocationRequest request, CancellationToken ct)
    {
        var created = await catalog.CreateLocationAsync(CurrentActor, request, ct);
        return CreatedAtAction(nameof(Locations), null, created);
    }

    [HttpPut("locations/{locationId:int}")]
    [ProducesResponseType<AdminLocationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<AdminLocationDto> UpdateLocation(int locationId, SaveLocationRequest request, CancellationToken ct) =>
        catalog.UpdateLocationAsync(locationId, CurrentActor, request, ct);

    /// <summary>Activates or deactivates a venue. Events that already use it keep it.</summary>
    [HttpPut("locations/{locationId:int}/status")]
    [ProducesResponseType<AdminLocationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminLocationDto> SetLocationStatus(int locationId, SetActiveRequest request, CancellationToken ct) =>
        catalog.SetLocationActiveAsync(locationId, CurrentActor, request, ct);

    // ---------- Events ----------

    /// <summary>Every event (drafts, cancelled and past too), newest start first. Edit or cancel them via /organizer/events.</summary>
    [HttpGet("events")]
    [ProducesResponseType<PagedResult<EventSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<PagedResult<EventSummaryDto>> Events([FromQuery] AdminEventQueryParameters query, CancellationToken ct) =>
        catalog.GetEventsAsync(CurrentActor, query, ct);

    /// <summary>Shows or hides the event in Home's featured list. Only published events that haven't ended can be featured.</summary>
    [HttpPut("events/{eventId:int}/featured")]
    [ProducesResponseType<EventDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<EventDetailsDto> SetFeatured(int eventId, SetFeaturedRequest request, CancellationToken ct) =>
        catalog.SetFeaturedAsync(eventId, CurrentActor, request, ct);
}
