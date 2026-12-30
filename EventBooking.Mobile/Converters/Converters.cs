using System.Globalization;
using System.Text.RegularExpressions;
using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Converters;

// Display-only conversions used by the XAML bindings. No business rules here.

/// <summary>true ⇄ false.</summary>
public sealed class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

/// <summary>Parameter "TextIfTrue|TextIfFalse".</summary>
public sealed class BoolToTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var parts = (parameter as string ?? "Yes|No").Split('|');
        return value is true ? parts[0] : parts.ElementAtOrDefault(1) ?? string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>A count with its noun, given as the parameter: "1 seat", "3 seats".</summary>
public sealed class PluralConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Helpers.Plural.Of(value is int count ? count : 0, parameter as string ?? "item");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>True when the value is not null (and not an empty string). Parameter "invert" flips it.</summary>
public sealed class HasValueConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var has = value switch
        {
            null => false,
            string s => !string.IsNullOrWhiteSpace(s),
            int i => i > 0,
            _ => true,
        };
        return parameter as string == "invert" ? !has : has;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Shows a UTC date from the API in the phone's local time. Parameter = .NET format string.</summary>
public sealed class UtcToLocalConverter : IValueConverter
{
    public const string DefaultFormat = "ddd, dd MMM yyyy · h:mm tt";

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DateTime d) return null;
        var local = (d.Kind == DateTimeKind.Local ? d : DateTime.SpecifyKind(d, DateTimeKind.Utc)).ToLocalTime();
        return local.ToString(parameter as string ?? DefaultFormat, culture);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>0 → "Free", otherwise rupees ("₹1,250"). The seeded venues are in India.</summary>
public sealed class MoneyConverter : IValueConverter
{
    private static readonly CultureInfo India = CultureInfo.GetCultureInfo("en-IN");

    /// <summary>A price: 0 is shown as "Free".</summary>
    public static string Format(decimal amount) => amount == 0 ? "Free" : FormatAmount(amount);

    /// <summary>A sum of money such as revenue: 0 is shown as ₹0.</summary>
    public static string FormatAmount(decimal amount) => amount.ToString(amount % 1 == 0 ? "C0" : "C2", India);

    /// <summary>ConverterParameter "amount" formats revenue and totals (₹0 instead of "Free").</summary>
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is decimal d ? (parameter as string == "amount" ? FormatAmount(d) : Format(d)) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Enum name → words in title case: "BookingConfirmed" → "Booking Confirmed".</summary>
public sealed partial class EnumToTextConverter : IValueConverter
{
    public static string ToText(object? value)
    {
        var name = value?.ToString() ?? string.Empty;
        name = DigitBoundaries().Replace(name, " ");
        return SplitWords().Replace(name, " $1").Trim();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => ToText(value);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex SplitWords();

    [GeneratedRegex("(?<=[a-z])(?=[0-9])|(?<=[0-9])(?=[A-Z])")]
    private static partial Regex DigitBoundaries();
}

/// <summary>
/// Colour for a status (booking, event, role, active). Chips use parameter "soft" for the background
/// and "text" for the label: a light tint with coloured text, or a deep tint with bright text in dark mode.
/// </summary>
public sealed class StatusColorConverter : IValueConverter
{
    public static readonly Color Green = Color.FromArgb("#1B873F");
    public static readonly Color Grey = Color.FromArgb("#6E6E6E");
    public static readonly Color Red = Color.FromArgb("#C62828");
    public static readonly Color Amber = Color.FromArgb("#B26A00");
    public static readonly Color Purple = Color.FromArgb("#512BD4");

    public static readonly Color Blue = Color.FromArgb("#4F46E5");

    public static Color Soft(Color color) => IsDark ? DarkTint(color).Background : color.WithAlpha(0.11f);
    public static Color OnSoft(Color color) => IsDark ? DarkTint(color).Text : color;

    // Dark theme: a deep solid tint with bright text, instead of a saturated block. Solid, so it reads on photos too.
    private static (Color Background, Color Text) DarkTint(Color color) =>
        color == Green ? (Color.FromArgb("#0F3B24"), Color.FromArgb("#4ADE80"))
        : color == Red ? (Color.FromArgb("#451A1A"), Color.FromArgb("#FCA5A5"))
        : color == Amber ? (Color.FromArgb("#3D2C0B"), Color.FromArgb("#FCD34D"))
        : color == Purple ? (Color.FromArgb("#2E2452"), Color.FromArgb("#C4B5FD"))
        : color == Blue ? (Color.FromArgb("#252B55"), Color.FromArgb("#A5B4FC"))
        : (Color.FromArgb("#273449"), Color.FromArgb("#CBD5E1"));

    private static bool IsDark => Application.Current?.RequestedTheme == AppTheme.Dark;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => parameter switch
    {
        "soft" => Soft(ColorOf(value)),
        "text" => OnSoft(ColorOf(value)),
        _ => ColorOf(value),
    };

    private static Color ColorOf(object? value) => value switch
    {
        BookingDisplayStatus.Upcoming => Green,
        BookingDisplayStatus.Completed => Grey,
        BookingDisplayStatus.Cancelled => Red,
        BookingStatus.Confirmed => Green,
        BookingStatus.Cancelled => Red,
        EventStatus.Published => Green,
        EventStatus.Draft => Amber,
        EventStatus.Cancelled => Red,
        PasswordResetStatus.Pending => Amber,
        PasswordResetStatus.Completed => Green,
        PasswordResetStatus.Rejected => Red,
        UserRole.Admin => Blue,
        UserRole.Organizer => Purple,
        UserRole.User => Grey,
        true => Green,
        false => Red,
        _ => Grey,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Banner URL → image source. Uploaded banners are saved with the host the organizer used
/// (for example localhost); the path is re-pointed at this app's API address so the Android
/// emulator (10.0.2.2) can load them too. Null → the placeholder picture.
/// </summary>
public sealed class ImageUrlConverter : IValueConverter
{
    public const string Placeholder = "event_placeholder.png";

    /// <summary>Set at startup from the API configuration.</summary>
    public static Uri? ApiBaseUri { get; set; }

    public static string Resolve(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return Placeholder;

        if (ApiBaseUri is not null && uri.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return new UriBuilder(uri) { Scheme = ApiBaseUri.Scheme, Host = ApiBaseUri.Host, Port = ApiBaseUri.Port }.Uri.ToString();

        return uri.ToString();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var resolved = Resolve(value as string);
        return resolved == Placeholder
            ? ImageSource.FromFile(Placeholder)
            : new UriImageSource { Uri = new Uri(resolved), CachingEnabled = true, CacheValidity = TimeSpan.FromDays(1) };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>"Jane Q. Doe" → "JD"; used for the profile avatar.</summary>
public sealed class InitialsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var parts = (value as string ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => (parts[0][..1] + parts[^1][..1]).ToUpperInvariant()
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Toolbar bell: with a dot when there are unread notifications.</summary>
public sealed class BellIconConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        ImageSource.FromFile(value is > 0 ? "ic_bell_bar_dot.png" : "ic_bell_bar.png");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
