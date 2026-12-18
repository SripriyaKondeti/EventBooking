using System.Windows.Input;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// Header for pages you can go back from: a visible Back button followed by the page title.
/// Replaces the platform back arrow, which on Windows is a small icon in the window's title bar.
/// </summary>
public sealed class BackTitleView : Grid
{
    public BackTitleView(Page page, ICommand back)
    {
        ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)];
        ColumnSpacing = 14;
        VerticalOptions = LayoutOptions.Center;

        var button = new Button
        {
            Text = "←  Back",
            Command = back,
            Style = (Style)Application.Current!.Resources["OutlineButton"],
            FontSize = 14,
            Padding = new Thickness(14, 6),
            MinimumHeightRequest = 36,
            VerticalOptions = LayoutOptions.Center,
            AutomationId = "BackButton",
        };
        SemanticProperties.SetDescription(button, "Go back");

        var title = new Label
        {
            Style = (Style)Application.Current.Resources["PageHeaderTitle"],
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
        };
        // Some pages change their title after loading (for example "Attendees · <event>").
        title.SetBinding(Label.TextProperty, new Binding(nameof(Page.Title), source: page));

        Add(button);
        Add(title);
        SetColumn((IView)title, 1);
    }
}
