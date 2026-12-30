using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// Top of a dashboard: "Good afternoon, Sai" and today's date, followed by what the page shows (Subtitle).
/// The greeting is worked out again each time the page is shown, so it follows the clock and the signed-in user.
/// </summary>
public sealed class WelcomeHeader : VerticalStackLayout
{
    public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
        nameof(Subtitle), typeof(string), typeof(WelcomeHeader), null, propertyChanged: (h, _, _) => ((WelcomeHeader)h).Refresh());

    private readonly Label _greeting = new()
    {
        FontFamily = "OpenSansSemibold",
        FontSize = 24,
        LineBreakMode = LineBreakMode.TailTruncation,
    };

    private readonly Label _date = new() { FontSize = 13 };
    private Page? _page;

    public WelcomeHeader()
    {
        Spacing = 2;
        _greeting.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#0F172A"), Colors.White);
        _date.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#64748B"), Color.FromArgb("#94A3B8"));
        SemanticProperties.SetHeadingLevel(_greeting, SemanticHeadingLevel.Level1);
        Children.Add(_greeting);
        Children.Add(_date);

        Loaded += (_, _) =>
        {
            Refresh();
            if (_page is null && FindPage() is { } page)
            {
                _page = page;
                page.Appearing += (_, _) => Refresh();
            }
        };
    }

    /// <summary>What the page shows, after the date: "Platform Overview".</summary>
    public string? Subtitle
    {
        get => (string?)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    /// <summary>"Good morning" before noon, "Good afternoon" until 5 PM, then "Good evening".</summary>
    public static string GreetingFor(DateTime now) => now.Hour switch
    {
        < 12 => "Good morning",
        < 17 => "Good afternoon",
        _ => "Good evening",
    };

    private void Refresh()
    {
        var now = DateTime.Now;
        var name = IPlatformApplication.Current?.Services.GetService<IAuthService>()?.CurrentUser?.FullName;
        var firstName = name?.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        _greeting.Text = firstName is null ? GreetingFor(now) : $"{GreetingFor(now)}, {firstName}";

        var date = now.ToString("dddd, d MMMM yyyy");
        _date.Text = string.IsNullOrWhiteSpace(Subtitle) ? date : $"{date}  ·  {Subtitle}";
    }

    private Page? FindPage()
    {
        Element? e = this;
        while (e is not null and not Page) e = e.Parent;
        return e as Page;
    }
}
