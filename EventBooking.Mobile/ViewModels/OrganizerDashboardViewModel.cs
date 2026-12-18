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

/// <summary>Organizer home: totals and seats booked per category. The events themselves are on the My events tab.</summary>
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

    /// <summary>Seats booked per category, for the bar chart.</summary>
    public ObservableCollection<ChartBar> CategoryBars { get; } = [];

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            Dashboard = await _organizer.GetDashboardAsync();

            CategoryBars.Clear();
            foreach (var bar in ChartBar.From(Dashboard.CategoryStats ?? [], Converters.MoneyConverter.FormatAmount))
                CategoryBars.Add(bar);
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private Task OpenMyEventsAsync() => _navigation.GoToAsync($"//{AppRoutes.MyEvents}");
}
