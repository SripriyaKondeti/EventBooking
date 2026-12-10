using System.ComponentModel.DataAnnotations;

namespace EventBooking.API.Auth;

/// <summary>
/// Bound from the "Jwt" section. Issuer, audience and lifetimes live in appsettings.json;
/// the signing key must come from user secrets or an environment variable (Jwt__SigningKey).
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>HMAC-SHA256 key. At least 32 characters (256 bits).</summary>
    [Required(ErrorMessage = "Jwt:SigningKey is missing. Set it with: dotnet user-secrets set \"Jwt:SigningKey\" \"<random 64 chars>\""),
     MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters.")]
    public string SigningKey { get; set; } = string.Empty;

    [Range(1, 120)]
    public int AccessTokenMinutes { get; set; } = 15;
}
