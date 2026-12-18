using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// "My events" tab for organizers and admins: their own events, seats left, edit and attendees.
/// Admins also get a summary of just their own events here, because their Home shows platform-wide totals.
/// Organizers already see that summary on their Home, so it is not repeated.
/// </summary>
public partial class MyEventsViewModel : BaseViewModel
{
    private readonly IOrganizerService _organizer;
    private readonly INavigationService _navigation;
    private readonly IAuthService _auth;

    public MyEventsViewModel(IOrganizerService organizer, INavigationService navigation, IAuthService auth)
    {
        _organizer = organizer;
        _navigation = navigation;
        _auth = auth;
        Title = "My events";
    }

    public ObservableCollection<EventSummary> Events { get; } = [];

    /// <summary>Totals for the signed-in admin's own events. Null for organizers.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSummary))]
    public partial OrganizerDashboard? Summary { get; set; }

    public bool ShowSummary => Summary is not null;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            var isAdmin = _auth.CurrentUser?.IsAdmin == true;
            var summaryTask = isAdmin ? _organizer.GetDashboardAsync() : Task.FromResult<OrganizerDashboard>(null!);
            var list = await _organizer.GetMyEventsAsync();
            Summary = isAdmin ? await summaryTask : null;
            Events.Clear();
            // Running and upcoming first (soonest first), then finished ones.
            foreach (var e in list.OrderBy(e => e.IsCompleted).ThenBy(e => e.StartDateTime))
                Events.Add(e);
            IsEmpty = Events.Count == 0;
        });
        IsRefreshing = false;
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
