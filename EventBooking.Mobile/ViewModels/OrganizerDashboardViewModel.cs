using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>One bar of a simple bar chart: label, value and its share of the largest value (0..1).</summary>
public sealed record ChartBar(string Label, int Value, double Fraction, string Detail)
{
    public static IReadOnlyList<ChartBar> From(IEnumerable<CategoryBookingStats> stats, Func<decimal, string> money)
    {
        var list = stats.Where(s => s.Events > 0 || s.SeatsBooked > 0).OrderByDescending(s => s.SeatsBooked).ToList();
        var max = Math.Max(1, list.Count == 0 ? 1 : list.Max(s => s.SeatsBooked));
        return list.Select(s => new ChartBar(
            s.CategoryName,
            s.SeatsBooked,
            (double)s.SeatsBooked / max,
            $"{Count(s.SeatsBooked, "seat")} · {Count(s.ConfirmedBookings, "booking")} · {Count(s.Events, "event")} · {money(s.Revenue)}")).ToList();
    }

    private static string Count(int n, string noun) => n == 1 ? $"1 {noun}" : $"{n} {noun}s";
}

/// <summary>Organizer home: totals, the next events, seats booked per category and links to the organizer screens.</summary>
public partial class OrganizerDashboardViewModel : SectionedHomeViewModel
{
    public const int UpcomingCount = 4;

    private readonly IOrganizerService _organizer;
    private readonly INavigationService _navigation;

    public OrganizerDashboardViewModel(IOrganizerService organizer, INavigationService navigation)
    {
        _organizer = organizer;
        _navigation = navigation;
        Title = "Organizer";
    }

    public override string LinksTitle => "Management";
    public override string LinksIcon => "ic_ticket.png";
    public override string DetailTitle => "Statistics by category";
    public override IReadOnlyList<ManagementLink> Links => field ??=
    [
        new("My Events", "ic_calendar.png", OpenMyEventsCommand),
        new("New Event", "ic_note.png", CreateEventCommand),
        new("Explore Events", "ic_search.png", OpenExploreCommand),
    ];

    [ObservableProperty]
    public partial OrganizerDashboard? Dashboard { get; set; }

    /// <summary>Seats booked per category, for the bar chart.</summary>
    public ObservableCollection<ChartBar> CategoryBars { get; } = [];

    /// <summary>Dashboard: the organizer's soonest published events.</summary>
    public ObservableCollection<EventSummary> UpcomingEvents { get; } = [];

    /// <summary>Set after loading, so the "none" text does not flash up first.</summary>
    [ObservableProperty]
    public partial bool HasNoUpcoming { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            Dashboard = await _organizer.GetDashboardAsync();

            CategoryBars.SyncWith(ChartBar.From(Dashboard.CategoryStats ?? [], Converters.MoneyConverter.FormatAmount));
            UpcomingEvents.SyncWith((Dashboard.UpcomingEventList ?? []).Take(UpcomingCount));
            HasNoUpcoming = UpcomingEvents.Count == 0;
        });
        IsRefreshing = false;
    }

    /// <summary>An event on the dashboard: opens its attendees and seat numbers.</summary>
    [RelayCommand]
    private Task OpenEventAsync(EventSummary? item) =>
        item is null ? Task.CompletedTask : _navigation.GoToAsync(AppRoutes.Attendees,
            new Dictionary<string, object> { [NavParams.EventId] = item.EventId });

    [RelayCommand] private Task OpenMyEventsAsync() => _navigation.GoToAsync($"//{AppRoutes.MyEvents}");
    [RelayCommand] private Task CreateEventAsync() => _navigation.GoToAsync(AppRoutes.EventEditor);
    [RelayCommand] private Task OpenExploreAsync() => _navigation.GoToAsync($"//{AppRoutes.Explore}");
}
