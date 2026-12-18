using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Seat statistics and attendee list for one event. Receives <see cref="NavParams.EventId"/>.
/// Admins can also cancel a single attendee's booking from here.
/// </summary>
public partial class AttendeesViewModel : BaseViewModel, IQueryAttributable
{
    private const int MaxReasonLength = 500;

    private readonly IOrganizerService _organizer;
    private readonly IBookingService _bookings;
    private readonly IAuthService _auth;
    private readonly IDialogService _dialogs;

    public AttendeesViewModel(IOrganizerService organizer, IBookingService bookings, IAuthService auth, IDialogService dialogs)
    {
        _organizer = organizer;
        _bookings = bookings;
        _auth = auth;
        _dialogs = dialogs;
        Title = "Attendees";
    }

    /// <summary>Shows the Cancel booking button on rows. The API also enforces this.</summary>
    public bool IsAdmin => _auth.CurrentUser?.IsAdmin == true;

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

    /// <summary>Admin only: cancels one attendee's booking, frees its seats and notifies the attendee.</summary>
    [RelayCommand]
    private async Task CancelBookingAsync(Attendee? attendee)
    {
        if (attendee is not { CanCancel: true } || !IsAdmin) return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Cancel booking",
            $"Cancel booking {attendee.BookingReference} for {attendee.FullName}? " +
            $"Their {attendee.SeatCount} seat(s) will be released and they will be notified.",
            accept: "Cancel booking",
            cancel: "Keep it");
        if (!confirmed) return;

        var reason = await _dialogs.PromptAsync("Reason (optional)",
            "Why is this booking being cancelled? The attendee sees this in their booking details.",
            accept: "Continue", cancel: "Skip");
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason is { Length: > MaxReasonLength }) reason = reason[..MaxReasonLength];

        var ok = await RunBusyAsync(() =>
            _bookings.CancelAsync(attendee.BookingId, new CancelBookingRequest(reason)));

        // Reload either way: on failure (e.g. the event started meanwhile) the list shows the current state.
        var error = ErrorMessage;
        await LoadAsync();
        if (ok && !HasError)
            SuccessMessage = $"Booking {attendee.BookingReference} was cancelled and its seats released.";
        else
            ErrorMessage ??= error;
    }
}
