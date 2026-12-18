namespace EventBooking.Models.Enums;

public enum NotificationType : byte
{
    BookingConfirmed = 1,
    BookingCancelled = 2,
    EventUpdated = 3,
    EventCancelled = 4,

    /// To every administrator: a user asked for a password reset.
    PasswordResetRequested = 5,

    /// To the user: an administrator reset their password.
    PasswordReset = 6
}
