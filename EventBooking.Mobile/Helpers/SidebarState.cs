namespace EventBooking.Mobile.Helpers;

/// <summary>
/// Whether the desktop sidebar of the homes is shown. Toggled by the ☰ button next to the page title
/// (Controls/BackTitleView), followed by every home's sidebar (Controls/SectionNav), and saved between app starts.
/// </summary>
public static class SidebarState
{
    private const string CollapsedKey = "sidebar.collapsed";

    /// <summary>Raised after the sidebar is shown or hidden.</summary>
    public static event Action? Changed;

    public static bool IsCollapsed
    {
        get => Preferences.Default.Get(CollapsedKey, false);
        private set => Preferences.Default.Set(CollapsedKey, value);
    }

    /// <summary>The Home section to open, chosen in the sidebar of another page; taken by the Home when it shows.</summary>
    public static ViewModels.HomeSection? PendingSection { get; set; }

    public static void Toggle()
    {
        IsCollapsed = !IsCollapsed;
        Changed?.Invoke();
    }
}
