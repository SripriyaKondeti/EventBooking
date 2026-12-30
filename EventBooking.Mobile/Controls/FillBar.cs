namespace EventBooking.Mobile.Controls;

/// <summary>
/// A rounded bar filled from 0 to 1. The Windows ProgressBar draws its empty part as a hairline.
/// With ColorByFill the bar warns as it fills: indigo, amber from 60 %, red from 90 % (seats nearly gone).
/// Any value above zero shows at least a short stub, so "1 of 800" does not look empty.
/// </summary>
public sealed class FillBar : Grid
{
    public static readonly BindableProperty FractionProperty = BindableProperty.Create(
        nameof(Fraction), typeof(double), typeof(FillBar), 0d, propertyChanged: (bar, _, _) => ((FillBar)bar).ShowFraction());

    public static readonly BindableProperty ColorByFillProperty = BindableProperty.Create(
        nameof(ColorByFill), typeof(bool), typeof(FillBar), false, propertyChanged: (bar, _, _) => ((FillBar)bar).ShowFraction());

    private const double MinimumVisible = 0.015;
    private static readonly Color Normal = Color.FromArgb("#818CF8");
    private static readonly Color Filling = Color.FromArgb("#FBBF24");
    private static readonly Color AlmostFull = Color.FromArgb("#F87171");

    private readonly BoxView _fill = new() { CornerRadius = 4 };

    public FillBar()
    {
        HeightRequest = 8;
        ColumnSpacing = 0;
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition());

        var track = new BoxView { CornerRadius = 4 };
        track.SetAppTheme(BoxView.ColorProperty, Color.FromArgb("#E2E8F0"), Color.FromArgb("#273449"));
        this.Add(track);
        this.SetColumnSpan(track, 2);
        this.Add(_fill);
        ShowFraction();
    }

    public double Fraction
    {
        get => (double)GetValue(FractionProperty);
        set => SetValue(FractionProperty, value);
    }

    public bool ColorByFill
    {
        get => (bool)GetValue(ColorByFillProperty);
        set => SetValue(ColorByFillProperty, value);
    }

    /// <summary>The bar's color for a fill level when ColorByFill is on.</summary>
    public static Color ColorFor(double fraction) => fraction >= 0.9 ? AlmostFull : fraction >= 0.6 ? Filling : Normal;

    private void ShowFraction()
    {
        var fraction = Math.Clamp(Fraction, 0, 1);
        var shown = fraction > 0 ? Math.Max(fraction, MinimumVisible) : 0;
        ColumnDefinitions[0].Width = new GridLength(shown, GridUnitType.Star);
        ColumnDefinitions[1].Width = new GridLength(1 - shown, GridUnitType.Star);
        _fill.IsVisible = fraction > 0;
        _fill.Color = ColorByFill ? ColorFor(fraction) : Normal;
    }
}
