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

/// <summary>Organizer home: totals, bookings per category and the organizer's own events with seats left.</summary>
public partial class OrganizerDashboardViewModel : BaseViewModel
{
    private readonly IOrganizerService _organizer;
    private readonly INavigationService _navigation;

    public OrganizerDashboardViewModel(IOrganizerService organizer, INavigationService navigation)
    {
        _organizer = organizer;
        _navigation = navigation;
        Title = "Dashboard";
    }

    [ObservableProperty]
    public partial OrganizerDashboard? Dashboard { get; set; }

    public ObservableCollection<EventSummary> MyEvents { get; } = [];

    /// <summary>Seats booked per category, for the bar chart.</summary>
    public ObservableCollection<ChartBar> CategoryBars { get; } = [];

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            var dashboardTask = _organizer.GetDashboardAsync();
            var eventsTask = _organizer.GetMyEventsAsync();
            await Task.WhenAll(dashboardTask, eventsTask);

            Dashboard = dashboardTask.Result;

            CategoryBars.Clear();
            foreach (var bar in ChartBar.From(Dashboard.CategoryStats ?? [], Converters.MoneyConverter.FormatAmount))
                CategoryBars.Add(bar);

            MyEvents.Clear();
            // Running and upcoming first (soonest first), then finished ones.
            foreach (var e in eventsTask.Result.OrderBy(e => e.IsCompleted).ThenBy(e => e.StartDateTime))
                MyEvents.Add(e);
            IsEmpty = MyEvents.Count == 0;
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
