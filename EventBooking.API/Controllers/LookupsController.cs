using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Lookups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>Categories and venues for filters and the event editor. Public.</summary>
[Route(RoutePrefix + "lookups")]
[AllowAnonymous]
public sealed class LookupsController(ILookupService lookups) : ApiControllerBase
{
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<CategoryDto>> Categories(CancellationToken ct) => lookups.GetCategoriesAsync(ct);

    [HttpGet("locations")]
    [ProducesResponseType<IReadOnlyList<LocationDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<LocationDto>> Locations(CancellationToken ct) => lookups.GetLocationsAsync(ct);
}
