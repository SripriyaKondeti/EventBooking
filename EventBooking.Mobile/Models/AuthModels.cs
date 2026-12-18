namespace EventBooking.Mobile.Models;

public record RegisterRequest(string FullName, string Email, string Password, string? PhoneNumber);

public record LoginRequest(string Email, string Password);

public record RefreshTokenRequest(string RefreshToken);

public record UpdateProfileRequest(string FullName, string? PhoneNumber);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record ForgotPasswordRequest(string Email);

public record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserInfo User);

/// Matches the API's UserDto.
public record UserInfo(int UserId, string FullName, string Email, string? PhoneNumber, UserRole Role)
{
    public bool IsOrganizer => Role is UserRole.Organizer or UserRole.Admin;
    public bool IsAdmin => Role == UserRole.Admin;
}
