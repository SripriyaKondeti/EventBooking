using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EventBooking.Mobile.ViewModels;

public enum HomeSection { Dashboard, Detail, Extra }

/// <summary>
/// Home of an admin, an organizer or a user: a sidebar (Controls/SectionNav) with
/// Dashboard, a group of links that opens in place, and one or two more sections.
/// On desktop the same sidebar is shown beside the pages it opens (Controls/SidebarHost).
/// </summary>
public abstract partial class SectionedHomeViewModel : BaseViewModel
{
    /// <summary>The group that opens and closes, for example "Management".</summary>
    public abstract string LinksTitle { get; }
    public virtual string LinksIcon => "ic_users.png";
    public abstract IReadOnlyList<ManagementLink> Links { get; }

    /// <summary>False when there is only one link: the row then opens it directly.</summary>
    public bool HasLinkGroup => Links.Count > 1;

    /// <summary>A link with a row of its own below the group, for example the user's "Explore Events"; null when the role has none.</summary>
    public virtual ManagementLink? StandaloneLink => null;
    public bool HasStandaloneLink => StandaloneLink is not null;

    /// <summary>The section next to Dashboard, for example "Statistics by Category"; null when the role has none (users).</summary>
    public abstract string? DetailTitle { get; }
    public bool HasDetail => DetailTitle is not null;
    public virtual string DetailIcon => "ic_tag.png";

    /// <summary>One more section below that one, or null when the role has none.</summary>
    public virtual string? ExtraTitle => null;
    public virtual string ExtraIcon => "ic_calendar.png";
    public bool HasExtra => ExtraTitle is not null;

    // At most one of these is true; when neither is, the dashboard shows.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDashboardSelected))]
    public partial bool IsDetailSelected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDashboardSelected))]
    public partial bool IsExtraSelected { get; set; }

    public bool IsDashboardSelected => !IsOnOtherPage && !IsDetailSelected && !IsExtraSelected;

    [ObservableProperty]
    public partial bool IsLinksExpanded { get; set; }

    /// <summary>
    /// True when this is the sidebar of another page (My Events, a Management table, My Details...), not of the Home itself:
    /// then none of the Home's sections is highlighted, and choosing one goes back to the Home (see <see cref="GoHome"/>).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDashboardSelected))]
    public partial bool IsOnOtherPage { get; set; }

    /// <summary>The group row opens its only link directly (My Bookings): highlighted on that page.</summary>
    [ObservableProperty]
    public partial bool IsLinksRowCurrent { get; set; }

    /// <summary>Opens the Home on the given section. Set for the sidebar of another page.</summary>
    public Func<HomeSection, Task>? GoHome { get; set; }

    /// <summary>Makes this the sidebar of another page, highlighting the link that opened it (none when <paramref name="linkTitle"/> matches no link).</summary>
    public void ShowAsSidebarOf(string? linkTitle)
    {
        IsOnOtherPage = true;
        (IsDetailSelected, IsExtraSelected) = (false, false);
        foreach (var link in Links) link.IsCurrent = link.Title == linkTitle;
        if (StandaloneLink is { } own) own.IsCurrent = own.Title == linkTitle;
        var current = Links.Any(l => l.IsCurrent);
        IsLinksRowCurrent = current && !HasLinkGroup;
        if (current && HasLinkGroup) IsLinksExpanded = true;
    }

    /// <summary>Shows a section of the Home.</summary>
    public void Select(HomeSection section) => (IsDetailSelected, IsExtraSelected) =
        (section == HomeSection.Detail, section == HomeSection.Extra);

    [RelayCommand] private Task ShowDashboard() => Show(HomeSection.Dashboard);
    [RelayCommand] private Task ShowDetail() => Show(HomeSection.Detail);
    [RelayCommand] private Task ShowExtra() => Show(HomeSection.Extra);

    private Task Show(HomeSection section)
    {
        if (GoHome is { } goHome) return goHome(section);
        Select(section);
        return Task.CompletedTask;
    }

    [RelayCommand]
    private void ToggleLinks()
    {
        if (HasLinkGroup) IsLinksExpanded = !IsLinksExpanded;
        else Links[0].OpenCommand.Execute(null);
    }
}
