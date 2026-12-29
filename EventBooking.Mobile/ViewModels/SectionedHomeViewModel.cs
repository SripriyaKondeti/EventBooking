using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Home of an admin, an organizer or a user: a sidebar (Controls/SectionNav) with
/// Dashboard, a group of links that opens in place, and one or two more sections.
/// </summary>
public abstract partial class SectionedHomeViewModel : BaseViewModel
{
    /// <summary>The group that opens and closes, for example "Management".</summary>
    public abstract string LinksTitle { get; }
    public virtual string LinksIcon => "ic_users.png";
    public abstract IReadOnlyList<ManagementLink> Links { get; }

    /// <summary>False when there is only one link: the row then opens it directly.</summary>
    public bool HasLinkGroup => Links.Count > 1;

    /// <summary>The section next to Dashboard, for example "Statistics by category".</summary>
    public abstract string DetailTitle { get; }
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

    public bool IsDashboardSelected => !IsDetailSelected && !IsExtraSelected;

    [ObservableProperty]
    public partial bool IsLinksExpanded { get; set; }

    [RelayCommand] private void ShowDashboard() => (IsDetailSelected, IsExtraSelected) = (false, false);
    [RelayCommand] private void ShowDetail() => (IsExtraSelected, IsDetailSelected) = (false, true);
    [RelayCommand] private void ShowExtra() => (IsDetailSelected, IsExtraSelected) = (false, true);

    [RelayCommand]
    private void ToggleLinks()
    {
        if (HasLinkGroup) IsLinksExpanded = !IsLinksExpanded;
        else Links[0].OpenCommand.Execute(null);
    }
}
