using System.Globalization;
using System.Text.RegularExpressions;
using EventBooking.Mobile.Converters;

namespace EventBooking.Mobile.Helpers;

/// <summary>
/// Search used by every search bar: the text is split into words, and an item matches when each word
/// appears (case ignored) in at least one of its fields. "music hyderabad" finds music events in Hyderabad.
/// Apostrophes are ignored ("new years" finds "New Year's"), punctuation separates words
/// ("street-food" is "street" and "food"), and "1,499" is the number 1499. The API's event search follows
/// the same rules.
/// </summary>
public static partial class GlobalSearch
{
    /// <summary>The words of the search text; empty when there is nothing to search for.</summary>
    public static string[] Terms(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var cleaned = DigitGroupSeparator().Replace(WithoutApostrophes(text), "");
        return NonWordCharacters().Split(cleaned).Where(t => t.Length > 0).ToArray();
    }

    /// <summary>True when there are no terms, or every term is found in one of the fields.</summary>
    public static bool Matches(string[] terms, params string?[] fields)
    {
        if (terms.Length == 0) return true;

        var cleaned = new string?[fields.Length];
        for (var i = 0; i < fields.Length; i++)
            cleaned[i] = fields[i] is { } f ? WithoutApostrophes(f) : null;

        foreach (var term in terms)
        {
            var found = false;
            foreach (var field in cleaned)
            {
                if (field is not null && field.Contains(term, StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    break;
                }
            }
            if (!found) return false;
        }
        return true;
    }

    /// <summary>An enum as the words shown in the app, e.g. "Booking Confirmed".</summary>
    public static string Text(Enum value) => EnumToTextConverter.ToText(value);

    /// <summary>
    /// A date in the forms people type: "Sun Sunday 14 Feb February 2027 14/02/2027".
    /// UTC values are shown in local time, so they are searched in local time too.
    /// </summary>
    public static string Date(DateTime value)
    {
        var local = value.Kind == DateTimeKind.Utc ? value.ToLocalTime() : value;
        return local.ToString("ddd dddd d MMM MMMM yyyy dd/MM/yyyy", CultureInfo.InvariantCulture);
    }

    public static string? Date(DateTime? value) => value is DateTime d ? Date(d) : null;

    /// <summary>An amount as digits ("1499", "249.5"), plus "Free" for zero.</summary>
    public static string Amount(decimal value) =>
        value == 0 ? "0 Free" : value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>A whole number as digits, e.g. a seat or event count.</summary>
    public static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>"Active" or "Inactive", as the status chips show it.</summary>
    public static string Active(bool isActive) => isActive ? "Active" : "Inactive";

    private static string WithoutApostrophes(string text) =>
        text.Contains('\'') || text.Contains('’') ? text.Replace("'", "").Replace("’", "") : text;

    [GeneratedRegex(@"(?<=\d),(?=\d)")]
    private static partial Regex DigitGroupSeparator();

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWordCharacters();
}
