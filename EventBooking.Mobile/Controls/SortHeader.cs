using System.ComponentModel;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// A table column header that sorts the table when double-clicked (double-tapped on touch screens):
/// ascending first, then descending. The sorted column shows ▲ or ▼ after its title.
/// <code>&lt;controls:SortHeader Title="Name" SortKey="Name" Sort="{Binding Sort}" Style="{StaticResource TableHeadText}" /&gt;</code>
/// </summary>
public class SortHeader : Label
{
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SortHeader), string.Empty, propertyChanged: (b, _, _) => ((SortHeader)b).Refresh());

    public static readonly BindableProperty SortKeyProperty =
        BindableProperty.Create(nameof(SortKey), typeof(string), typeof(SortHeader), string.Empty, propertyChanged: (b, _, _) => ((SortHeader)b).Refresh());

    public static readonly BindableProperty SortProperty =
        BindableProperty.Create(nameof(Sort), typeof(TableSort), typeof(SortHeader), propertyChanged: OnSortChanged);

    public SortHeader()
    {
        // Padding gives a taller double-click target than the line of text, while the header stays
        // centred like the plain "Actions" header next to it. (Filling the cell drew the text at the top on Windows.)
        Padding = new Thickness(0, 8);

        var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        doubleTap.Tapped += (_, _) => Sort?.Toggle(SortKey);
        GestureRecognizers.Add(doubleTap);
        ToolTipProperties.SetText(this, "Double-Click to Sort");
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The column's key in the view model's sort map.</summary>
    public string SortKey
    {
        get => (string)GetValue(SortKeyProperty);
        set => SetValue(SortKeyProperty, value);
    }

    public TableSort? Sort
    {
        get => (TableSort?)GetValue(SortProperty);
        set => SetValue(SortProperty, value);
    }

    private static void OnSortChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var header = (SortHeader)bindable;
        if (oldValue is TableSort old) old.PropertyChanged -= header.OnSortPropertyChanged;
        if (newValue is TableSort sort) sort.PropertyChanged += header.OnSortPropertyChanged;
        header.Refresh();
    }

    private void OnSortPropertyChanged(object? sender, PropertyChangedEventArgs e) => Refresh();

    private void Refresh()
    {
        var arrow = Sort?.Arrow(SortKey) ?? string.Empty;

        // Sorted column: a solid ▲ or ▼. Every other column: a faint ⇅, so it is clear it can be sorted.
        FormattedText = new FormattedString
        {
            Spans =
            {
                new Span { Text = Title },
                new Span
                {
                    Text = arrow.Length == 0 ? "  ⇅" : $" {arrow}",
                    TextColor = arrow.Length == 0 ? Color.FromArgb("#94A3B8") : null,
                },
            },
        };

        var state = arrow switch { "▲" => ", sorted ascending", "▼" => ", sorted descending", _ => string.Empty };
        SemanticProperties.SetDescription(this, $"{Title}{state}. Double-tap to sort.");
    }
}
