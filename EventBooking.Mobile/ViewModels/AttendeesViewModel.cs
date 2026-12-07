using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Seat statistics and attendee list for one event. Receives <see cref="NavParams.EventId"/>.</summary>
public partial class AttendeesViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IOrganizerService _organizer;

    public AttendeesViewModel(IOrganizerService organizer)
    {
        _organizer = organizer;
        Title = "Attendees";
    }

    [ObservableProperty]
    public partial int EventId { get; set; }

    [ObservableProperty]
    public partial EventStats? Stats { get; set; }

    public ObservableCollection<Attendee> Attendees { get; } = [];

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.EventId, out var id))
        {
            EventId = Convert.ToInt32(id);
            LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            var statsTask = _organizer.GetEventStatsAsync(EventId);
            var attendeesTask = _organizer.GetAttendeesAsync(EventId);
            await Task.WhenAll(statsTask, attendeesTask);

            Stats = statsTask.Result;
            Title = $"Attendees · {Stats.Title}";

            Attendees.Clear();
            // Confirmed first, then newest booking first.
            foreach (var a in attendeesTask.Result.OrderBy(a => a.Status).ThenByDescending(a => a.BookedAt))
                Attendees.Add(a);
            IsEmpty = Attendees.Count == 0;
        });
        IsRefreshing = false;
    }
}
