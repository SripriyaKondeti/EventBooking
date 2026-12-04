namespace EventBooking.Models.Enums;

public enum NotificationType : byte
{
    BookingConfirmed = 1,
    BookingCancelled = 2,
    EventUpdated = 3,
    EventCancelled = 4
}
