using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace EventBooking.Mobile.Helpers;

/// <summary>
/// Client-side checks that mirror the API's DataAnnotations. They only improve the user
/// experience; the API always validates again.
/// </summary>
public static partial class InputValidator
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 100;

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && EmailRegex().IsMatch(email.Trim());

    public static bool IsValidPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return true;
        var value = phone.Trim();
        return value.Length <= 20 && new PhoneAttribute().IsValid(value);
    }

    public static bool IsValidHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

}
