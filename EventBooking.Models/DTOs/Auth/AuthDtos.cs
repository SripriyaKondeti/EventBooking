using System.ComponentModel.DataAnnotations;
using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Auth;

public record RegisterRequest
{
    // An attribute, not IValidatableObject: that runs only once every attribute has passed,
    // so a bad name would go unreported while another field is wrong.
    [Required, RegularExpression(@"^\s*\S[\s\S]{0,98}\S\s*$",
        ErrorMessage = "Full name must be between 2 and 100 characters after trimming whitespace.")]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$"), StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;

    [Phone, StringLength(20)]
    public string? PhoneNumber { get; init; }
}

public record LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    public string Password { get; init; } = string.Empty;
}

/// Used by POST /auth/refresh and POST /auth/logout.
public record RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}

/// Body for PUT /auth/me. The email can't be changed here (it is the login name).
public record UpdateProfileRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    /// Null or empty removes the phone number.
    [Phone, StringLength(20)]
    public string? PhoneNumber { get; init; }
}

/// Body for POST /auth/change-password.
public record ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;
}

/// <summary>
/// Body for POST /auth/forgot-password. Sends a reset request to the administrators;
/// the answer is the same whether or not the email is registered.
/// </summary>
public record ForgotPasswordRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = string.Empty;
}

/// Returned by register, login and refresh.
public record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserDto User);

public record UserDto(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    UserRole Role);
