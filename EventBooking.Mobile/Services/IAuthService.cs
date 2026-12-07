using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Services;

/// <summary>Login, registration and the signed-in user. Stores tokens through ITokenStore.</summary>
public interface IAuthService
{
    UserInfo? CurrentUser { get; }
    bool IsSignedIn { get; }

    Task<UserInfo> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserInfo> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task LogoutAsync(CancellationToken ct = default);
}
