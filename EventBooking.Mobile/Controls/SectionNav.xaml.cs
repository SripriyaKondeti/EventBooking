using System.Globalization;
using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// Sidebar of the admin, organizer and user homes; a row of buttons on phones.
/// On desktop the ☰ next to the page title (Helpers/SidebarState) slides it out of the way and back.
/// </summary>
public partial class SectionNav : ContentView
{
    private const double ExpandedWidth = 248;
    private const double GapToContent = 20;
    private const string AnimationName = "SidebarSlide";

    /// <summary>"My Details" or "Change Password" on those pages: the account links open with it highlighted.</summary>
    public string? CurrentAccountLink { get; set; }

    public SectionNav()
    {
        InitializeComponent();
        AccountSection.BindingContext = PhoneAccountButton.BindingContext =
            IPlatformApplication.Current?.Services.GetService<AccountMenuViewModel>();
        // The page outlives a sign-out, so read the user each time the sidebar is shown.
        Loaded += (_, _) =>
        {
            ShowUser();
            ClearHover();
            ShowAccountLinks(CurrentAccountLink is not null);
            HighlightAccountLink();
            ApplyCollapsed(SidebarState.IsCollapsed, animate: false);
            SidebarState.Changed += OnSidebarStateChanged;
        };
        Unloaded += (_, _) => SidebarState.Changed -= OnSidebarStateChanged;
    }

    private void OnSidebarStateChanged() => ApplyCollapsed(SidebarState.IsCollapsed, animate: IsLoaded);

    /// <summary>
    /// Slides the sidebar's width and its gap to the content together, fading it a little.
    /// Hidden at the end, so a collapsed sidebar takes no space at all.
    /// </summary>
    private void ApplyCollapsed(bool collapsed, bool animate)
    {
        this.AbortAnimation(AnimationName);

        void Show(double t) // 0 = gone, 1 = fully open
        {
            Sidebar.WidthRequest = ExpandedWidth * t;
            Sidebar.Margin = new Thickness(0, 0, GapToContent * t, 0);
            Sidebar.Opacity = t;
        }

        var from = Sidebar.IsVisible ? Sidebar.WidthRequest / ExpandedWidth : 0;
        var to = collapsed ? 0 : 1;
        if (!collapsed) Sidebar.IsVisible = DeviceInfo.Idiom != DeviceIdiom.Phone;

        if (!animate || from == to)
        {
            Show(to);
            Sidebar.IsVisible = !collapsed && DeviceInfo.Idiom != DeviceIdiom.Phone;
            return;
        }

        new Animation(Show, from, to, Easing.CubicInOut)
            .Commit(this, AnimationName, length: 220, finished: (_, cancelled) =>
            {
                if (cancelled) return;
                Show(to);
                if (collapsed) Sidebar.IsVisible = false;
            });
    }

    /// <summary>A row that opened another page never sees the pointer leave, so it would come back still highlighted.</summary>
    private void ClearHover()
    {
        foreach (var row in this.GetVisualTreeDescendants().OfType<Border>())
            VisualStateManager.GoToState(row, "Normal");
    }

    // One group open at a time: a small window has no room for both.
    private void OnAccountTapped(object? sender, TappedEventArgs e)
    {
        ShowAccountLinks(!AccountLinks.IsVisible);
        if (AccountLinks.IsVisible && BindingContext is SectionedHomeViewModel home) home.IsLinksExpanded = false;
    }

    private void OnLinksTapped(object? sender, TappedEventArgs e) => ShowAccountLinks(false);

    private void ShowAccountLinks(bool show)
    {
        AccountLinks.IsVisible = show;
        AccountChevron.Rotation = show ? 90 : 0;
    }

    private void HighlightAccountLink()
    {
        DetailsHighlight.IsVisible = CurrentAccountLink == "My Details";
        PasswordHighlight.IsVisible = CurrentAccountLink == "Change Password";
        DetailsText.TextColor = DetailsHighlight.IsVisible ? Colors.White : (Color)Application.Current!.Resources["SidebarText"];
        PasswordText.TextColor = PasswordHighlight.IsVisible ? Colors.White : (Color)Application.Current!.Resources["SidebarText"];
    }

    private void ShowUser()
    {
        var user = IPlatformApplication.Current?.Services.GetService<IAuthService>()?.CurrentUser;
        NameLabel.Text = user?.FullName;
        RoleLabel.Text = user?.Role.ToString();
        InitialsLabel.Text =
            (string)new InitialsConverter().Convert(user?.FullName, typeof(string), null, CultureInfo.CurrentCulture);
    }
}
