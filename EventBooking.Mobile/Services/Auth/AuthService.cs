using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services.Api;

namespace EventBooking.Mobile.Services.Auth;

public sealed class AuthService : IAuthService
{
    private readonly IApiClient _api;
    private readonly ITokenStore _store;

    public AuthService(IApiClient api, ITokenStore store, ITokenRefresher refresher)
    {
        _api = api;
        _store = store;
        refresher.SessionExpired += (_, _) =>
        {
            SessionExpired?.Invoke(this, EventArgs.Empty);
            SessionChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    public UserInfo? CurrentUser => _store.Current?.User;
    public bool IsSignedIn => _store.Current is not null;

    public event EventHandler? SessionChanged;
    public event EventHandler? SessionExpired;

    public async Task<bool> RestoreSessionAsync(CancellationToken ct = default)
    {
        var session = await _store.LoadAsync();
        if (session is null) return false;

        if (session.RefreshTokenExpiresAt <= DateTime.UtcNow)
        {
            await _store.ClearAsync();
            return false;
        }

        try
        {
            // Confirms the account still works and picks up role or name changes made by an admin.
            await GetProfileAsync(ct);
        }
        catch (ApiException ex) when (ex.IsNetworkError || ex.StatusCode >= System.Net.HttpStatusCode.InternalServerError)
        {
            // Offline or server trouble: stay signed in with what we have.
        }
        catch (ApiException ex) when (ex.IsUnauthorized || ex.IsForbidden)
        {
            await _store.ClearAsync();
        }

        SessionChanged?.Invoke(this, EventArgs.Empty);
        return IsSignedIn;
    }

    public async Task<UserInfo> LoginAsync(LoginRequest request, CancellationToken ct = default) =>
        await SaveAsync(await _api.PostAsync<AuthResponse>("auth/login", request, ct));

    public async Task<UserInfo> RegisterAsync(RegisterRequest request, CancellationToken ct = default) =>
        await SaveAsync(await _api.PostAsync<AuthResponse>("auth/register", request, ct));

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        var refreshToken = _store.Current?.RefreshToken;
        await _store.ClearAsync(); // forget locally first, so logout works offline too
        SessionChanged?.Invoke(this, EventArgs.Empty);

        if (refreshToken is null) return;
        try
        {
            await _api.PostAsync("auth/logout", new RefreshTokenRequest(refreshToken), ct);
        }
        catch (ApiException)
        {
            // The token expires on its own after 7 days; nothing else to do.
        }
    }

    public async Task<UserInfo> GetProfileAsync(CancellationToken ct = default) =>
        await UpdateStoredUserAsync(await _api.GetAsync<UserInfo>("auth/me", ct));

    public async Task<UserInfo> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct = default) =>
        await UpdateStoredUserAsync(await _api.PutAsync<UserInfo>("auth/me", request, ct));

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default) =>
        await SaveAsync(await _api.PostAsync<AuthResponse>("auth/change-password", request, ct));

    public Task RequestPasswordResetAsync(string email, CancellationToken ct = default) =>
        _api.PostAsync("auth/forgot-password", new ForgotPasswordRequest(email), ct);

    private async Task<UserInfo> SaveAsync(AuthResponse response)
    {
        await _store.SaveAsync(StoredSession.From(response));
        SessionChanged?.Invoke(this, EventArgs.Empty);
        return response.User;
    }

    private async Task<UserInfo> UpdateStoredUserAsync(UserInfo user)
    {
        if (_store.Current is { } session && session.User != user)
        {
            await _store.SaveAsync(session with { User = user });
            SessionChanged?.Invoke(this, EventArgs.Empty);
        }
        return user;
    }
}
