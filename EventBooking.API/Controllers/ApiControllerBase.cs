using EventBooking.API.Auth;
using EventBooking.Business.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>
/// Shared setup for all controllers: JSON in and out, automatic 400 for invalid bodies
/// ([ApiController]), and the signed-in caller as an <see cref="Actor"/>.
/// </summary>
[ApiController]
[Authorize] // secure by default; public actions opt out with [AllowAnonymous]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
public abstract class ApiControllerBase : ControllerBase
{
    public const string RoutePrefix = "api/v1/";

    /// <summary>The caller from the JWT. Only use on endpoints that require authentication.</summary>
    protected Actor CurrentActor => User.ToActor();

    /// <summary>The caller if a valid JWT was sent, otherwise null.</summary>
    protected Actor? OptionalActor => User.ToActorOrNull();
}
