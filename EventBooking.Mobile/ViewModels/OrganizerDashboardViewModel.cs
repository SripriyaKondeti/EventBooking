using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Organizer home: totals plus the organizer's own events.</summary>
public partial class OrganizerDashboardViewModel : BaseViewModel
{
    private readonly IOrganizerService _organizer;
    private readonly INavigationService _navigation;

    public OrganizerDashboardViewModel(IOrganizerService organizer, INavigationService navigation)
    {
        _organizer = organizer;
        _navigation = navigation;
        Title = "Organizer dashboard";
    }

    [ObservableProperty]
    public partial OrganizerDashboard? Dashboard { get; set; }

    public ObservableCollection<EventSummary> MyEvents { get; } = [];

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
            MyEvents.Clear();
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
