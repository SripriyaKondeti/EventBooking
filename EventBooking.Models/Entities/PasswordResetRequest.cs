using EventBooking.Models.Enums;

namespace EventBooking.Models.Entities;

/// <summary>
/// A "forgot password" request. There is no email service, so an administrator handles it:
/// they set a temporary password and give it to the user.
/// </summary>
public class PasswordResetRequest
{
    public int PasswordResetRequestId { get; set; }

    /// The user who forgot their password.
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public PasswordResetStatus Status { get; set; } = PasswordResetStatus.Pending;

    /// UTC.
    public DateTime RequestedAt { get; set; }

    /// UTC. Set if and only if the request is no longer pending.
    public DateTime? ResolvedAt { get; set; }

    /// The administrator who completed or rejected the request.
    public int? ResolvedByUserId { get; set; }
    public User? ResolvedBy { get; set; }

    /// Stops two administrators from handling the same request at once.
    public byte[] RowVersion { get; set; } = [];
}
