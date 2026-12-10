using System.Security.Claims;
using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Models.Enums;
using Microsoft.IdentityModel.JsonWebTokens;

namespace EventBooking.API.Auth;

/// <summary>Claim names used in our access tokens (inbound claim mapping is turned off).</summary>
public static class AppClaims
{
    public const string UserId = JwtRegisteredClaimNames.Sub;
    public const string Email = JwtRegisteredClaimNames.Email;
    public const string Name = JwtRegisteredClaimNames.Name;
    public const string Role = "role";
}

/// <summary>Role names for [Authorize(Roles = ...)]. They match the UserRole enum.</summary>
public static class Roles
{
    public const string Admin = nameof(UserRole.Admin);
    public const string Organizer = nameof(UserRole.Organizer);
    public const string User = nameof(UserRole.User);

    public const string OrganizerOrAdmin = Organizer + "," + Admin;
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>The signed-in caller as an Actor. Throws 401 if the token lacks the expected claims.</summary>
    public static Actor ToActor(this ClaimsPrincipal principal) =>
        principal.ToActorOrNull() ?? throw new UnauthorizedException("Your session is invalid. Please log in again.");

    /// <summary>Null for anonymous callers (public endpoints).</summary>
    public static Actor? ToActorOrNull(this ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return null;

        return int.TryParse(principal.FindFirstValue(AppClaims.UserId), out var userId)
               && Enum.TryParse<UserRole>(principal.FindFirstValue(AppClaims.Role), out var role)
               && Enum.IsDefined(role)
            ? new Actor(userId, role)
            : null;
    }
}
