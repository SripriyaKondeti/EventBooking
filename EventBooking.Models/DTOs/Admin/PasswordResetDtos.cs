using EventBooking.Models.Enums;

namespace EventBooking.Models.DTOs.Admin;

/// Row in the admin "Password resets" screen. Dates are UTC.
public record PasswordResetRequestDto(
    int PasswordResetRequestId,
    int UserId,
    string FullName,
    string Email,
    bool IsUserActive,
    PasswordResetStatus Status,
    DateTime RequestedAt,
    DateTime? ResolvedAt,
    string? ResolvedByName);

/// <summary>
/// Returned once when an administrator completes a request. <paramref name="TemporaryPassword"/> is not
/// stored anywhere in plain text and can't be read again: the administrator gives it to the user.
/// </summary>
public record PasswordResetCompletedDto(PasswordResetRequestDto Request, string TemporaryPassword);

/// Query string for GET /admin/password-resets. No status means every status.
public class PasswordResetQueryParameters
{
    public PasswordResetStatus? Status { get; init; }
}
