using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>Login, registration, the signed-in user and their profile. Tokens are kept in secure storage.</summary>
public interface IAuthService
{
    UserInfo? CurrentUser { get; }
    bool IsSignedIn { get; }

    /// <summary>Signed in, signed out or the profile changed.</summary>
    event EventHandler? SessionChanged;

    /// <summary>The refresh token stopped working (expired, revoked, deactivated): the user must sign in again.</summary>
    event EventHandler? SessionExpired;

    /// <summary>
    /// At app start: loads the saved session and checks it with the API (refreshing tokens if needed).
    /// Returns true when the user is still signed in. Offline, the saved session is kept.
    /// </summary>
    Task<bool> RestoreSessionAsync(CancellationToken ct = default);

    Task<UserInfo> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserInfo> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>Revokes the refresh token on the server (best effort) and forgets the session.</summary>
    Task LogoutAsync(CancellationToken ct = default);

    Task<UserInfo> GetProfileAsync(CancellationToken ct = default);
    Task<UserInfo> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct = default);

    /// <summary>Other devices are signed out; this device keeps working with the new tokens.</summary>
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default);

    /// <summary>Forgot password: sends a reset request to the administrators. Works without signing in.</summary>
    Task RequestPasswordResetAsync(string email, CancellationToken ct = default);
}
