using System.Security.Cryptography;
using System.Text;

namespace EventBooking.Business.Auth;

/// <summary>
/// Refresh tokens are 64 random bytes handed to the client once. Only their SHA-256 hash is
/// stored, so a leaked database can't be used to sign in.
/// </summary>
public static class RefreshTokenValue
{
    public static string Create() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_'); // URL-safe

    /// <summary>Upper-case hex SHA-256 (64 characters), as stored in RefreshTokens.TokenHash.</summary>
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
