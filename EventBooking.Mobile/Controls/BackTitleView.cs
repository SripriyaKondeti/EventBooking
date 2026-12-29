using System.Windows.Input;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// Page header. Pages you can go back from get a visible back arrow and a centred title;
/// a Home (no back command) gets its title on the left, in line with the page content.
/// Replaces the platform back arrow, which on Windows is a small icon in the window's title bar.
/// </summary>
public sealed class BackTitleView : Grid
{
    public BackTitleView(Page page, ICommand? back)
    {
        VerticalOptions = LayoutOptions.Center;
#if WINDOWS
        Margin = new Thickness(0, 8, 0, 0); // Windows places the toolbar icons a little below the title area's centre
#endif

        var title = new Label
        {
            Style = (Style)Application.Current!.Resources["PageHeaderTitle"],
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        // Some pages change their title after loading (for example "Attendees · <event>").
        title.SetBinding(Label.TextProperty, new Binding(nameof(Page.Title), source: page));

        if (back is null)
        {
            title.FontSize = 26;
            title.Margin = new Thickness(19, 0, 0, 0); // with the header's own inset: the pages' 24 padding
            Add(title);
            return;
        }

#if WINDOWS
        const double height = 36; // the Windows header is 48 high: with the 8 above, a taller button is cut off
        const double left = 23;   // with the header's own inset: the pages' 28 padding
#else
        const double height = 44;
        const double left = 4;
#endif
        const double side = left + 48 + 4;
        ColumnDefinitions = [new ColumnDefinition(side), new ColumnDefinition(GridLength.Star), new ColumnDefinition(side)];
        ColumnSpacing = 0;

        var button = new Button
        {
            Text = "←",
            Command = back,
            Style = (Style)Application.Current.Resources["OutlineButton"],
            FontSize = 20,
            FontFamily = "OpenSansSemibold",
            Padding = new Thickness(8, 0),
            WidthRequest = 48,
            HeightRequest = height,
            MinimumWidthRequest = 48,
            MinimumHeightRequest = height,
            Margin = new Thickness(left, 0, 0, 0),
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.Start,
            AutomationId = "BackButton",
        };
        SemanticProperties.SetDescription(button, "Go back");

        title.HorizontalTextAlignment = TextAlignment.Center;
        Add(button);
        Add(title);
        SetColumn((IView)title, 1);
    }
}
