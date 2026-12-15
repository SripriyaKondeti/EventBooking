using Microsoft.Maui.Layouts;

namespace EventBooking.Mobile.Controls;

// Page columns that stay readable on wide windows: the layout fills the page, but its children are
// measured and arranged in a centred column no wider than ColumnWidth. Done in the layout pass itself
// (not with HorizontalOptions="Center", which shrinks the column to its content, and not with margins
// changed after layout, which ScrollView on Windows does not settle).

/// <summary>A VerticalStackLayout whose content sits in a centred column of at most <see cref="ColumnWidth"/>.</summary>
public class CenteredStack : VerticalStackLayout
{
    public static readonly BindableProperty ColumnWidthProperty =
        BindableProperty.Create(nameof(ColumnWidth), typeof(double), typeof(CenteredStack), 960d,
            propertyChanged: (b, _, _) => ((CenteredStack)b).InvalidateMeasure());

    public double ColumnWidth
    {
        get => (double)GetValue(ColumnWidthProperty);
        set => SetValue(ColumnWidthProperty, value);
    }

    protected override ILayoutManager CreateLayoutManager() =>
        new CenteringLayoutManager(new VerticalStackLayoutManager(this), () => ColumnWidth);
}

/// <summary>A Grid whose content sits in a centred column of at most <see cref="ColumnWidth"/>.</summary>
public class CenteredGrid : Grid
{
    public static readonly BindableProperty ColumnWidthProperty =
        BindableProperty.Create(nameof(ColumnWidth), typeof(double), typeof(CenteredGrid), 960d,
            propertyChanged: (b, _, _) => ((CenteredGrid)b).InvalidateMeasure());

    public double ColumnWidth
    {
        get => (double)GetValue(ColumnWidthProperty);
        set => SetValue(ColumnWidthProperty, value);
    }

    protected override ILayoutManager CreateLayoutManager() =>
        new CenteringLayoutManager(new GridLayoutManager(this), () => ColumnWidth);
}

internal sealed class CenteringLayoutManager(ILayoutManager inner, Func<double> columnWidth) : ILayoutManager
{
    public Size Measure(double widthConstraint, double heightConstraint)
    {
        if (double.IsInfinity(widthConstraint))
            return inner.Measure(Math.Min(widthConstraint, columnWidth()), heightConstraint);

        var size = inner.Measure(Math.Min(widthConstraint, columnWidth()), heightConstraint);
        return new Size(widthConstraint, size.Height);
    }

    public Size ArrangeChildren(Rect bounds)
    {
        var width = Math.Min(bounds.Width, columnWidth());
        var x = bounds.X + Math.Max(0, (bounds.Width - width) / 2);
        inner.ArrangeChildren(new Rect(x, bounds.Y, width, bounds.Height));
        return bounds.Size;
    }
}
