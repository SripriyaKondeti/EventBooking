using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using EventBooking.Mobile.Views;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// On desktop, shows the Home's sidebar (SectionNav) beside the pages it opens, as it is beside the Dashboard,
/// with the page's own link highlighted. Phones keep their own layout: these pages open full screen there.
/// </summary>
public static class SidebarHost
{
    private const string HostId = "SidebarHost";

    /// <summary>
    /// Adds the sidebar as a page is first drawn. Adding it later, once the page is on screen, rebuilds the whole page:
    /// a visible stutter on long pages such as New Event.
    /// </summary>
    public static void Install() =>
        Microsoft.Maui.Handlers.PageHandler.Mapper.PrependToMapping(nameof(IContentView.Content), (_, view) =>
        {
            if (view is Page page && !_attaching) TryAttach(page);
        });

    private static bool _attaching; // setting the page's content below runs the mapping above again

    /// <summary>Puts the sidebar beside <paramref name="page"/> if it is a page the sidebar opens. False for other pages.</summary>
    public static bool TryAttach(Page page)
    {
        if (DeviceInfo.Idiom == DeviceIdiom.Phone || page is not ContentPage content) return false;
        if (!TryGetCurrent(page, out var link, out var accountLink)) return false;
        if (content.Content is Grid { ClassId: HostId } existing)
        {
            // Already has it; the link may have changed since (New Event becomes Edit once the event is known).
            if (existing.Children.FirstOrDefault() is SectionNav { BindingContext: SectionedHomeViewModel shown })
                shown.ShowAsSidebarOf(link == "New Event" && shown.Links.All(l => l.Title != link) ? "My Events" : link);
            return true;
        }

        var services = IPlatformApplication.Current?.Services;
        var role = services?.GetService<IAuthService>()?.CurrentUser?.Role;
        if (services is null || role is null) return false;

        SectionedHomeViewModel? sidebar = role switch
        {
            UserRole.Admin => services.GetService<AdminDashboardViewModel>(),
            UserRole.Organizer => services.GetService<OrganizerDashboardViewModel>(),
            _ => services.GetService<HomeViewModel>(),
        };
        if (sidebar is null) return false;

        // Organizers create events from "New Event"; an admin, who has no such link, from My Events.
        if (link == "New Event" && sidebar.Links.All(l => l.Title != link)) link = "My Events";
        sidebar.ShowAsSidebarOf(link);
        sidebar.GoHome = section =>
        {
            SidebarState.PendingSection = section;
            return Shell.Current.GoToAsync(AppRoutes.HomeFor(role), ShellNavigationService.Animate);
        };

        var nav = new SectionNav { BindingContext = sidebar, CurrentAccountLink = accountLink, Margin = new Thickness(24, 12, 0, 20) };
        var body = content.Content;
        // Moving the content leaves it for a moment without the page's data. Its dropdowns would then report
        // "nothing selected" and clear the page's filters (My Events would show a blank status). So it keeps the data.
        if (body is not null) body.BindingContext = content.BindingContext;
        _attaching = true;
        try
        {
            content.Content = null;
            var host = new Grid
            {
                ClassId = HostId,
                ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
            };
            host.Add(nav);
            if (body is not null)
            {
                host.Add(body);
                Grid.SetColumn(body, 1);
            }
            content.Content = host;
        }
        finally { _attaching = false; }
        return true;
    }

    /// <summary>Which sidebar link (or account link) opens this page; false for pages the sidebar does not open.</summary>
    private static bool TryGetCurrent(Page page, out string? link, out string? accountLink)
    {
        accountLink = null;
        link = page switch
        {
            MyEventsPage => "My Events",
            EventEditorPage { BindingContext: EventEditorViewModel { IsEditMode: true } } => "My Events",
            EventEditorPage => "New Event",
            ExplorePage => "Explore Events",
            MyBookingsPage => "My Bookings",
            AdminUsersPage => "Users and Roles",
            AdminEventsPage => "All Events",
            AdminCategoriesPage => "Categories",
            AdminLocationsPage => "Venues",
            AdminPasswordResetsPage => "Password Resets",
            _ => null,
        };
        accountLink = page switch
        {
            ProfilePage => "My Details",
            ChangePasswordPage => "Change Password",
            _ => null,
        };
        // Notifications opens from the bell, not the sidebar: it keeps its Back button.
        return link is not null || accountLink is not null;
    }
}
