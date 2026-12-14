using System.Net;
using System.Net.Http.Json;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services.Api;

namespace EventBooking.Mobile.Services.Auth;

/// <summary>Hands out a valid access token and swaps the refresh token for new tokens when needed.</summary>
public interface ITokenRefresher
{
    /// <summary>The access token, refreshed first if it expires within a few seconds. Null when signed out.</summary>
    Task<string?> GetValidAccessTokenAsync(CancellationToken ct = default);

    /// <summary>
    /// Called after a 401 for <paramref name="rejectedAccessToken"/>. Returns true when a newer access
    /// token is now available. On false the session has ended and <see cref="SessionExpired"/> was raised.
    /// </summary>
    Task<bool> TryRefreshAsync(string rejectedAccessToken, CancellationToken ct = default);

    /// <summary>The refresh token was rejected (expired, revoked, account deactivated): the user must sign in.</summary>
    event EventHandler? SessionExpired;
}

/// <summary>
/// Refresh strategy:
/// - refresh shortly before the access token expires (no failed request needed);
/// - if the API still answers 401, refresh once and retry (clock skew, revoked token);
/// - only one refresh runs at a time; parallel requests wait for it and reuse the result,
///   because the API rotates refresh tokens and treats reuse of an old one as theft.
/// </summary>
public sealed class TokenRefresher(ITokenStore store, HttpClient refreshClient, TimeProvider? time = null) : ITokenRefresher
{
    /// <summary>Refresh this long before expiry so a request doesn't leave with an almost-dead token.</summary>
    public static readonly TimeSpan EarlyRefresh = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public event EventHandler? SessionExpired;

    public async Task<string?> GetValidAccessTokenAsync(CancellationToken ct = default)
    {
        var session = store.Current;
        if (session is null) return null;

        if (session.AccessTokenExpiresAt - EarlyRefresh > Now())
            return session.AccessToken;

        return await TryRefreshAsync(session.AccessToken, ct) ? store.Current?.AccessToken : null;
    }

    public async Task<bool> TryRefreshAsync(string rejectedAccessToken, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var session = store.Current;
            if (session is null) return false;

            // Another request refreshed while this one waited: use its result.
            if (session.AccessToken != rejectedAccessToken && session.AccessTokenExpiresAt - EarlyRefresh > Now())
                return true;

            if (session.RefreshTokenExpiresAt <= Now())
            {
                await EndSessionAsync();
                return false;
            }

            HttpResponseMessage response;
            try
            {
                response = await refreshClient.PostAsJsonAsync("auth/refresh",
                    new RefreshTokenRequest(session.RefreshToken), ApiClient.Json, ct);
            }
            catch (HttpRequestException ex)
            {
                // Offline: keep the session, the user can retry when back online.
                throw new ApiException(ApiException.NetworkMessage, inner: ex);
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    var tokens = await response.Content.ReadFromJsonAsync<AuthResponse>(ApiClient.Json, ct)
                                 ?? throw new ApiException("The server sent an empty answer.", response.StatusCode);
                    await store.SaveAsync(StoredSession.From(tokens));
                    return true;
                }

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest)
                {
                    await EndSessionAsync();
                    return false;
                }

                // 5xx and similar: not the user's fault; keep the session.
                throw await ApiClient.ToExceptionAsync(response, ct);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task EndSessionAsync()
    {
        await store.ClearAsync();
        SessionExpired?.Invoke(this, EventArgs.Empty);
    }

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;
}
