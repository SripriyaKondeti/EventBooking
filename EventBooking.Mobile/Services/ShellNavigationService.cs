namespace EventBooking.Mobile.Services;

public sealed class ShellNavigationService : INavigationService
{
    private static readonly HashSet<string> TabRoutes =
    [
        AppRoutes.Home, AppRoutes.Explore, AppRoutes.MyBookings, AppRoutes.OrganizerDashboard, AppRoutes.MyEvents,
        AppRoutes.AdminDashboard,
    ];

    private string? _pendingOrigin;

    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null) =>
        MainThread.InvokeOnMainThreadAsync(() =>
        {
            // A button on one tab that opens another tab (for example Home > "See all" > My bookings)
            // remembers where it came from, so the new tab can offer Back.
            _pendingOrigin = IsTabSwitchFromTab(route) ? Shell.Current.CurrentState.Location.OriginalString : null;

            return parameters is null
                ? Shell.Current.GoToAsync(route)
                : Shell.Current.GoToAsync(route, parameters);
        });

    public Task GoBackAsync() => MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(".."));

    public void RunOnUiThread(Action action) => MainThread.BeginInvokeOnMainThread(action);

    /// <summary>
    /// The location the last navigation started from, if it switched from one tab's main page to another tab.
    /// Read once by AppShell after each navigation.
    /// </summary>
    public string? TakePendingOrigin()
    {
        var origin = _pendingOrigin;
        _pendingOrigin = null;
        return origin;
    }

    private static bool IsTabSwitchFromTab(string route)
    {
        if (!route.StartsWith("//", StringComparison.Ordinal)) return false;

        var target = route[2..].Split('?', '/')[0];
        var shell = Shell.Current;
        return TabRoutes.Contains(target)
               && shell.CurrentItem is TabBar                                // not from Login or Startup
               && shell.Navigation.NavigationStack.Count <= 1;              // from a tab's main page, not e.g. Booking confirmation
    }
}
