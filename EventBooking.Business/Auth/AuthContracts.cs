using EventBooking.Models.Entities;

namespace EventBooking.Business.Auth;

/// <summary>A signed access token and when it stops being accepted (UTC).</summary>
public sealed record IssuedAccessToken(string Token, DateTime ExpiresAt);

/// <summary>
/// Creates the short-lived access token (JWT). Implemented in the API project, which owns the
/// signing key and the JWT settings, so the Business layer stays free of token formats.
/// </summary>
public interface IAccessTokenIssuer
{
    IssuedAccessToken Issue(User user);
}

/// <summary>Bound from the "Jwt" configuration section.</summary>
public sealed class AuthOptions
{
    public const string SectionName = "Jwt";

    /// <summary>How long a refresh token can be used before the user must log in again.</summary>
    public int RefreshTokenDays { get; set; } = 7;
}

/// <summary>Bound from the "AdminAccount" configuration section (password from user secrets).</summary>
public sealed class AdminAccountOptions
{
    public const string SectionName = "AdminAccount";

    public string? Email { get; set; }
    public string FullName { get; set; } = "Administrator";
    public string? Password { get; set; }
}
