namespace EventBooking.Models.Enums;

/// Stored lifecycle state of an event (tinyint).
/// "Completed" is not stored; it is derived when EndDateTime has passed.
public enum EventStatus : byte
{
    Draft = 0,
    Published = 1,
    Cancelled = 2
}
