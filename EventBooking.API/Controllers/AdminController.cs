using EventBooking.API.Auth;
using EventBooking.Business.Interfaces;
using EventBooking.Models.DTOs.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.API.Controllers;

/// <summary>User management and password reset requests. Admins only.</summary>
[Route(RoutePrefix + "admin")]
[Authorize(Roles = Roles.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminController(IAdminService admin, IPasswordResetService passwordResets) : ApiControllerBase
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

    /// <summary>Forgot-password requests: pending first, then newest first. Filter with ?status=Pending.</summary>
    [HttpGet("password-resets")]
    [ProducesResponseType<IReadOnlyList<PasswordResetRequestDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<IReadOnlyList<PasswordResetRequestDto>> PasswordResets(
        [FromQuery] PasswordResetQueryParameters query, CancellationToken ct) =>
        passwordResets.GetRequestsAsync(CurrentActor, query, ct);

    /// <summary>
    /// Sets a temporary password and signs the user out everywhere. The password is in the response
    /// only this once: give it to the user. 409 if the request was already handled or the account is deactivated.
    /// </summary>
    [HttpPost("password-resets/{requestId:int}/complete")]
    [ProducesResponseType<PasswordResetCompletedDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<PasswordResetCompletedDto> CompletePasswordReset(int requestId, CancellationToken ct) =>
        passwordResets.CompleteAsync(requestId, CurrentActor, ct);

    /// <summary>Declines the request; the password stays the same. 409 if it was already handled.</summary>
    [HttpPost("password-resets/{requestId:int}/reject")]
    [ProducesResponseType<PasswordResetRequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<PasswordResetRequestDto> RejectPasswordReset(int requestId, CancellationToken ct) =>
        passwordResets.RejectAsync(requestId, CurrentActor, ct);
}
