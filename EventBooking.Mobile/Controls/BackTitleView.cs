using System.Windows.Input;
using EventBooking.Mobile.Helpers;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// Page header. Pages you can go back from get a visible back arrow and a centred title;
/// a Home (no back command) gets its title on the left, in line with the page content.
/// A page with no way back that is not a Home (Booking confirmation) passes centerTitle: a centred title, no arrow.
/// Replaces the platform back arrow, which on Windows is a small icon in the window's title bar.
/// </summary>
public sealed class BackTitleView : Grid
{
    public BackTitleView(Page page, ICommand? back, bool centerTitle = false)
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

        if (back is null && centerTitle)
        {
            title.HorizontalTextAlignment = TextAlignment.Center;
            Add(title);
            return;
        }

        if (back is null)
        {
            title.FontSize = 26;
            if (DeviceInfo.Idiom == DeviceIdiom.Phone)
            {
                title.Margin = new Thickness(19, 0, 0, 0); // with the header's own inset: the pages' 24 padding
                Add(title);
                return;
            }

            // Desktop homes: ☰, which shows and hides the sidebar (Helpers/SidebarState), lined up with it, then the app name.
            // No page title: the sidebar already says who is signed in and in which role.
            var menu = new Button
            {
                Text = "☰",
                Style = (Style)Application.Current!.Resources["OutlineButton"],
                FontSize = 18,
                Padding = new Thickness(0),
                WidthRequest = 40,
                MinimumWidthRequest = 40,
                HeightRequest = 36,
                MinimumHeightRequest = 36,
                Margin = new Thickness(19, 0, 0, 0),
                VerticalOptions = LayoutOptions.Center,
                AutomationId = "SidebarToggle",
            };
            menu.Clicked += (_, _) => SidebarState.Toggle();
            SemanticProperties.SetDescription(menu, "Show or Hide the Sidebar");
            ToolTipProperties.SetText(menu, "Show or Hide the Sidebar");
            menu.HorizontalOptions = LayoutOptions.Start;

            // The app name, centred in the header, in navy (white in dark theme).
            var brand = new Label
            {
                Text = "EventNest",
                FontFamily = "OpenSansSemibold",
                FontSize = 21,
                CharacterSpacing = 0.4,
                VerticalOptions = LayoutOptions.Center,
            };
            brand.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#0F172A"), Colors.White);
            SemanticProperties.SetHeadingLevel(brand, SemanticHeadingLevel.Level1);

            brand.HorizontalOptions = LayoutOptions.Center;
#if WINDOWS
            // The header stops short of the bell on the right: pad the left by that width to centre on the window.
            brand.Margin = new Thickness(68, 0, 0, 0);
#endif
            Add(menu);
            Add(brand);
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
        SemanticProperties.SetDescription(button, "Go Back");

        title.HorizontalTextAlignment = TextAlignment.Center;
        Add(button);
        Add(title);
        SetColumn((IView)title, 1);
    }
}
