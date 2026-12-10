using System.ComponentModel.DataAnnotations;
using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Admin;

/// Row in the admin user list.
public record AdminUserDto(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    UserRole Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt);

/// Body for PUT /admin/users/{id}/role. Promotes a user to Organizer, for example.
public record ChangeUserRoleRequest
{
    [Required, EnumDataType(typeof(UserRole))]
    public UserRole? Role { get; init; }
}

/// Body for PUT /admin/users/{id}/status. False deactivates the account and signs it out.
public record SetUserStatusRequest
{
    [Required]
    public bool? IsActive { get; init; }
}
