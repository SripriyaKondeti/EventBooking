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
