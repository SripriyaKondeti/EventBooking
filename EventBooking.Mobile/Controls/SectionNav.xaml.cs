using System.Globalization;
using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Controls;

/// <summary>Sidebar of the admin, organizer and user homes; a row of buttons on phones.</summary>
public partial class SectionNav : ContentView
{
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
            ShowAccountLinks(false);
        };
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

    private void ShowUser()
    {
        var user = IPlatformApplication.Current?.Services.GetService<IAuthService>()?.CurrentUser;
        NameLabel.Text = user?.FullName;
        RoleLabel.Text = user?.Role.ToString();
        InitialsLabel.Text = (string)new InitialsConverter().Convert(user?.FullName, typeof(string), null, CultureInfo.CurrentCulture);
    }
}
