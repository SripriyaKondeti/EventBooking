namespace EventBooking.Mobile.Helpers;

#if WINDOWS
using Microsoft.Maui.Controls.Handlers;
using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// On Windows the pages beside the sidebar change in place. Without this, MAUI slides each new page up from the bottom
/// (fading the old one out), even for navigation asked to be without animation: with the sidebar beside most pages,
/// that looked like the whole screen moving.
/// </summary>
public sealed class StillShellSectionHandler : ShellSectionHandler
{
    protected override StackNavigationManager CreateNavigationManager() =>
        new StillNavigationManager(MauiContext ?? throw new InvalidOperationException("MauiContext cannot be null"));

    private sealed class StillNavigationManager(IMauiContext mauiContext) : StackNavigationManager(mauiContext)
    {
        protected override NavigationTransitionInfo GetNavigationTransition(NavigationRequest args) =>
            new SuppressNavigationTransitionInfo();
    }
}

/// <summary>Lists (the tables, notifications) show their rows at once: by default Windows lets new rows drift up into place.</summary>
public static class StillLists
{
    public static void Install() =>
        Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler.Mapper.AppendToMapping(nameof(StillLists), (handler, _) =>
        {
            if (handler.PlatformView is Microsoft.UI.Xaml.Controls.ListViewBase list)
                list.ItemContainerTransitions = [];
        });
}
#endif
