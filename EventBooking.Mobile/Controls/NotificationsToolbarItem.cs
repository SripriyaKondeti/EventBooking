using EventBooking.Mobile.Converters;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Controls;

/// <summary>The bell next to the profile icon: a dot when there are unread notifications. Opens Notifications.</summary>
public class NotificationsToolbarItem : ToolbarItem
{
    private readonly NotificationBellViewModel? _bell = IPlatformApplication.Current?.Services.GetService<NotificationBellViewModel>();
    private Page? _page;

    public NotificationsToolbarItem()
    {
        AutomationId = "Notifications";
        if (_bell is null) return;

        Command = _bell.OpenCommand;
        // The text is the accessible name; only the icon is visible.
        SetBinding(TextProperty, Binding.Create(static (NotificationBellViewModel b) => b.UnreadCount, source: _bell, stringFormat: "Notifications ({0})"));
        SetBinding(IconImageSourceProperty, Binding.Create(static (NotificationBellViewModel b) => b.UnreadCount, source: _bell, converter: new BellIconConverter()));
    }

    // Update the count whenever the page with this bell is shown.
    protected override void OnParentSet()
    {
        base.OnParentSet();
        if (_page is not null) _page.Appearing -= OnPageAppearing;
        _page = Parent as Page;
        if (_page is not null) _page.Appearing += OnPageAppearing;
    }

    private void OnPageAppearing(object? sender, EventArgs e)
    {
        if (!OverlayPage.IsClosing) _bell?.RefreshCommand.Execute(null);
    }
}
