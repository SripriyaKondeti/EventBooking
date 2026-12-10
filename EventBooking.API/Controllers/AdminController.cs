using EventBooking.API.Auth;
using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>User management. Admins only.</summary>
[Route(RoutePrefix + "admin")]
[Authorize(Roles = Roles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminController(IAdminService admin) : ApiControllerBase
{
    [HttpGet("users")]
    [ProducesResponseType<IReadOnlyList<AdminUserDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<AdminUserDto>> Users(CancellationToken ct) => admin.GetUsersAsync(CurrentActor, ct);

    /// <summary>Changes a user's role (e.g. to Organizer). The user is signed out and must log in again.</summary>
    [HttpPut("users/{userId:int}/role")]
    [ProducesResponseType<AdminUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminUserDto> ChangeRole(int userId, ChangeUserRoleRequest request, CancellationToken ct) =>
        admin.ChangeRoleAsync(userId, CurrentActor, request, ct);

    /// <summary>Activates or deactivates an account. Deactivated users can't log in or refresh.</summary>
    [HttpPut("users/{userId:int}/status")]
    [ProducesResponseType<AdminUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AdminUserDto> SetStatus(int userId, SetUserStatusRequest request, CancellationToken ct) =>
        admin.SetStatusAsync(userId, CurrentActor, request, ct);
}
