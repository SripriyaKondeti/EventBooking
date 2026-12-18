namespace EventBooking.Models.Enums;

/// Stored state of a forgot-password request (tinyint).
public enum PasswordResetStatus : byte
{
    /// Waiting for an administrator.
    Pending = 1,

    /// An administrator set a temporary password.
    Completed = 2,

    /// An administrator declined the request.
    Rejected = 3
}
