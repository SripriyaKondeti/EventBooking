using EventBooking.Models.Enums;

namespace EventBooking.Models.Entities;

public class User : AuditableEntity
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;

    /// Stored lower-case; unique.
    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    /// New sign-ups get the User role.
    public int RoleId { get; set; } = (int)UserRole.User;
    public Role Role { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAt { get; set; }

    /// Events this user owns as an organizer
    public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
