using System.Globalization;
using System.Text;

namespace EventBooking.Mobile.Services.Api;

/// <summary>Builds "?a=1&amp;b=x" from optional values; nulls are left out, dates are sent as UTC ISO 8601.</summary>
public sealed class QueryString
{
    private readonly StringBuilder _sb = new();

    public QueryString Add(string name, object? value)
    {
        if (value is null) return this;
        var text = value switch
        {
            string s when string.IsNullOrWhiteSpace(s) => null,
            string s => s.Trim(),
            DateTime d => (d.Kind == DateTimeKind.Local ? d.ToUniversalTime() : DateTime.SpecifyKind(d, DateTimeKind.Utc))
                .ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            bool b => b ? "true" : "false",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
        if (text is null) return this;

        _sb.Append(_sb.Length == 0 ? '?' : '&')
           .Append(Uri.EscapeDataString(name)).Append('=').Append(Uri.EscapeDataString(text));
        return this;
    }

    public override string ToString() => _sb.ToString();
}
