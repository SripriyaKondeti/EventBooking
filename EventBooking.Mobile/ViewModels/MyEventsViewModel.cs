using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// "My events" tab for organizers and admins: their own events, seats left, edit and attendees.
/// Admins also get a summary of just their own events here, because their Home shows platform-wide totals.
/// Organizers already see that summary on their Home, so it is not repeated.
/// </summary>
public partial class MyEventsViewModel : BaseViewModel
{
    private const string AllStatuses = "All Statuses";

    private readonly IOrganizerService _organizer;
    private readonly INavigationService _navigation;
    private readonly IAuthService _auth;
    private IReadOnlyList<EventSummary> _all = [];

    public MyEventsViewModel(IOrganizerService organizer, INavigationService navigation, IAuthService auth)
    {
        _organizer = organizer;
        _navigation = navigation;
        _auth = auth;
        Title = "My Events";
    }

    public PagedList<EventSummary> Pager { get; } = new("event");

    /// <summary>Double-click a column header to sort; see Controls/SortHeader.</summary>
    public TableSort Sort => field ??= new(() => ApplyFilter(keepPage: false));

    private static readonly Dictionary<string, Func<EventSummary, object?>> SortColumns = new()
    {
        ["Event"] = e => e.Title,
        ["Date"] = e => e.StartDateTime,
        ["Venue"] = e => e.VenueName,
        ["Booked"] = e => e.BookedSeats,
        ["Status"] = e => e.StatusText,
    };

    /// <summary>The events on the current page.</summary>
    public ObservableCollection<EventSummary> Events => Pager.Items;

    /// <summary>"All Statuses" plus each status.</summary>
    public IReadOnlyList<string> StatusOptions { get; } = [AllStatuses, .. Enum.GetNames<EventStatus>()];

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial string? SelectedStatus { get; set; } = AllStatuses;

    public string EmptyText => _all.Count == 0 ? "You haven't created any events yet." : "No events match these filters.";

    /// <summary>Totals for the signed-in admin's own events. Null for organizers.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSummary))]
    public partial OrganizerDashboard? Summary { get; set; }

    public bool ShowSummary => Summary is not null;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    partial void OnSearchTextChanged(string? value) => ApplyFilter(keepPage: false);
    partial void OnSelectedStatusChanged(string? value) => ApplyFilter(keepPage: false);

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            var isAdmin = _auth.CurrentUser?.IsAdmin == true;
            var summaryTask = isAdmin ? _organizer.GetDashboardAsync() : Task.FromResult<OrganizerDashboard>(null!);
            var list = await _organizer.GetMyEventsAsync();
            Summary = isAdmin ? await summaryTask : null;
            // Running and upcoming first (soonest first), then finished ones.
            _all = list.OrderBy(e => e.IsCompleted).ThenBy(e => e.StartDateTime).ToList();
            ApplyFilter(keepPage: true);
        });
        IsRefreshing = false;
    }

    private void ApplyFilter(bool keepPage)
    {
        var terms = GlobalSearch.Terms(SearchText);
        IEnumerable<EventSummary> matches = _all.Where(e => GlobalSearch.Matches(terms,
            e.Title, e.CategoryName, e.VenueName, e.City, e.StatusText, GlobalSearch.Amount(e.Fee), e.IsFeatured ? "Featured" : null,
            GlobalSearch.Date(e.StartDateTime)));
        if (Enum.TryParse<EventStatus>(SelectedStatus, out var status))
            matches = matches.Where(e => e.Status == status);

        Pager.SetSource(Sort.Apply(matches, SortColumns), keepPage);
        IsEmpty = Pager.TotalCount == 0;
        OnPropertyChanged(nameof(EmptyText));
    }

    [RelayCommand]
    private Task CreateEventAsync() => _navigation.GoToAsync(AppRoutes.EventEditor);

    [RelayCommand]
    private Task EditEventAsync(EventSummary? item) =>
        item is null
            ? Task.CompletedTask
            : _navigation.GoToAsync(AppRoutes.EventEditor,
                new Dictionary<string, object> { [NavParams.EventId] = item.EventId });

    [RelayCommand]
    private Task ViewAttendeesAsync(EventSummary? item) =>
        item is null
            ? Task.CompletedTask
            : _navigation.GoToAsync(AppRoutes.Attendees,
                new Dictionary<string, object> { [NavParams.EventId] = item.EventId });
}
