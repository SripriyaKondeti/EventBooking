namespace EventBooking.Mobile.Controls;

/// <summary>A rounded bar filled from 0 to 1. The Windows ProgressBar draws its empty part as a hairline.</summary>
public sealed class FillBar : Grid
{
    public static readonly BindableProperty FractionProperty = BindableProperty.Create(
        nameof(Fraction), typeof(double), typeof(FillBar), 0d, propertyChanged: (bar, _, _) => ((FillBar)bar).ShowFraction());

    private readonly BoxView _fill = new() { CornerRadius = 3 };

    public FillBar()
    {
        HeightRequest = 6;
        ColumnSpacing = 0;
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition());

        var track = new BoxView { CornerRadius = 3 };
        track.SetAppTheme(BoxView.ColorProperty, Color.FromArgb("#E6EAF2"), Color.FromArgb("#253046"));
        _fill.SetDynamicResource(BoxView.ColorProperty, "Primary");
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

    private void ShowFraction()
    {
        var fraction = Math.Clamp(Fraction, 0, 1);
        ColumnDefinitions[0].Width = new GridLength(fraction, GridUnitType.Star);
        ColumnDefinitions[1].Width = new GridLength(1 - fraction, GridUnitType.Star);
        _fill.IsVisible = fraction > 0;
    }
}
