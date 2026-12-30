namespace EventBooking.Mobile.Models;

// Mirrors of the API enums. The API sends them as strings (JsonStringEnumConverter),
// so names must match the backend exactly; numeric values do not matter here.

public enum UserRole
{
    Admin,
    Organizer,
    User
}

public enum EventStatus
{
    Draft,
    Published,
    Cancelled
}

public enum EventSortBy
{
    StartDate,
    Popularity,
    Fee
}

/// Column the admin events table is sorted by; matches the API's AdminEventSortBy.
public enum AdminEventSortBy
{
    Date,
    Title,
    Venue,
    Booked,
    Status
}

public enum BookingStatus
{
    Confirmed,
    Cancelled
}

public enum BookingDisplayStatus
{
    Upcoming,
    Completed,
    Cancelled
}

public enum NotificationType
{
    BookingConfirmed,
    BookingCancelled,
    EventUpdated,
    EventCancelled,
    PasswordResetRequested,
    PasswordReset
}

public enum PasswordResetStatus
{
    Pending = 1,
    Completed = 2,
    Rejected = 3
}
