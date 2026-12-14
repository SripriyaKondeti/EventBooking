using System.Text.Json;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services.Api;

namespace EventBooking.Mobile.Services.Auth;

/// <summary>The signed-in session: both tokens, their expiry times (UTC) and the user.</summary>
public sealed record StoredSession(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    UserInfo User)
{
    public static StoredSession From(AuthResponse r) =>
        new(r.AccessToken, AsUtc(r.AccessTokenExpiresAt), r.RefreshToken, AsUtc(r.RefreshTokenExpiresAt), r.User);

    private static DateTime AsUtc(DateTime d) => d.Kind == DateTimeKind.Utc ? d : DateTime.SpecifyKind(d, DateTimeKind.Utc);
}

/// <summary>Keeps the session between app starts. Tokens never go to Preferences or plain files.</summary>
public interface ITokenStore
{
    /// <summary>The session in memory (loaded by <see cref="LoadAsync"/>), or null when signed out.</summary>
    StoredSession? Current { get; }

    Task<StoredSession?> LoadAsync();
    Task SaveAsync(StoredSession session);
    Task ClearAsync();
}

/// <summary>
/// Stores the session in the platform's secure storage (Android Keystore, iOS Keychain,
/// Windows DPAPI) through MAUI SecureStorage.
/// </summary>
public sealed class SecureTokenStore(ISecureStorage storage) : ITokenStore
{
    private const string Key = "eventbooking.session";

    public StoredSession? Current { get; private set; }

    public async Task<StoredSession?> LoadAsync()
    {
        try
        {
            var json = await storage.GetAsync(Key);
            Current = json is null ? null : JsonSerializer.Deserialize<StoredSession>(json, ApiClient.Json);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or System.Security.Cryptography.CryptographicException)
        {
            // Unreadable (app reinstalled, keystore reset, older format): start signed out.
            storage.Remove(Key);
            Current = null;
        }
        return Current;
    }

    public async Task SaveAsync(StoredSession session)
    {
        Current = session;
        await storage.SetAsync(Key, JsonSerializer.Serialize(session, ApiClient.Json));
    }

    public Task ClearAsync()
    {
        Current = null;
        storage.Remove(Key);
        return Task.CompletedTask;
    }
}

/// <summary>Keeps the session in memory only. Used by tests.</summary>
public sealed class InMemoryTokenStore : ITokenStore
{
    public StoredSession? Current { get; private set; }
    public Task<StoredSession?> LoadAsync() => Task.FromResult(Current);
    public Task SaveAsync(StoredSession session) { Current = session; return Task.CompletedTask; }
    public Task ClearAsync() { Current = null; return Task.CompletedTask; }
}
