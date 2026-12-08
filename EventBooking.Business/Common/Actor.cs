using EventBooking.Models.Entities;
using EventBooking.Models.Enums;

namespace EventBooking.Business.Common;

/// <summary>
/// The signed-in user making the request. Controllers build it from the JWT claims
/// (user id and role) and pass it to the services, which use it for ownership checks.
/// </summary>
public sealed record Actor(int UserId, UserRole Role)
{
    public bool IsAdmin => Role == UserRole.Admin;

    /// <summary>The event's organizer, or an admin.</summary>
    public bool CanManage(Event ev) => IsAdmin || ev.OrganizerId == UserId;

    /// <summary>The booking's owner, or an admin.</summary>
    public bool Owns(Booking booking) => IsAdmin || booking.UserId == UserId;
}
