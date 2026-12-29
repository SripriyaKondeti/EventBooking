using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Event information, seats left and booking status, with Book Now when booking is possible.
/// Receives <see cref="NavParams.EventId"/>. The API decides; this only explains the state.
/// </summary>
public partial class EventDetailsViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IEventService _events;
    private readonly IBookingService _bookings;
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public EventDetailsViewModel(IEventService events, IBookingService bookings, IAuthService auth, INavigationService navigation)
    {
        _events = events;
        _bookings = bookings;
        _auth = auth;
        _navigation = navigation;
        Title = "Event Details";
    }

    [ObservableProperty]
    public partial int EventId { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BookNowCommand), nameof(ManageEventCommand))]
    [NotifyPropertyChangedFor(nameof(BookingStatusText), nameof(CanManage), nameof(SeatsText), nameof(ShowStatus))]
    public partial EventDetails? Event { get; set; }

    /// <summary>The user's confirmed booking for this event, if any (one booking per user and event).</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BookNowCommand))]
    [NotifyPropertyChangedFor(nameof(BookingStatusText), nameof(HasMyBooking))]
    public partial BookingSummary? MyBooking { get; set; }

    public bool HasMyBooking => MyBooking is not null;

    /// <summary>The event's organizer or an admin can open the editor from here.</summary>
    public bool CanManage => Event is not null && _auth.CurrentUser is { } u &&
                             (u.IsAdmin || (u.Role == UserRole.Organizer && u.UserId == Event.OrganizerId));

    /// <summary>
    /// Only attendee (User) accounts book seats; organizers and admins don't see Book now.
    /// Signed-out visitors count as attendees, so Book now sends them to Login.
    /// </summary>
    public bool IsAttendee => _auth.CurrentUser is null or { Role: UserRole.User };

    /// <summary>Published is the normal state, so only Draft and Cancelled get a label.</summary>
    public bool ShowStatus => Event is { Status: not EventStatus.Published };

    public string SeatsText => Event is null ? string.Empty : $"{Event.AvailableSeats} of {Event.Capacity} seats available";

    /// <summary>Why the event can or can't be booked, in the order the API checks it.</summary>
    public string BookingStatusText => Describe(Event, MyBooking, DateTime.UtcNow);

    public static string Describe(EventDetails? e, BookingSummary? mine, DateTime utcNow)
    {
        if (e is null) return string.Empty;
        if (e.Status == EventStatus.Cancelled)
            return string.IsNullOrWhiteSpace(e.CancellationReason) ? "This event was cancelled." : $"This event was cancelled: {e.CancellationReason}";
        if (e.Status == EventStatus.Draft) return "Draft: not visible to users yet.";
        if (e.IsCompleted) return "This event has ended.";
        if (e.StartDateTime <= utcNow) return "This event has started; booking is closed.";
        if (mine is not null) return $"You're booked: {Helpers.Plural.Of(mine.SeatCount, "seat")}, ref {mine.BookingReference}.";
        if (e.AvailableSeats <= 0) return "Sold out.";
        if (e.AvailableSeats <= 5) return $"Hurry, only {Helpers.Plural.Of(e.AvailableSeats, "seat")} left!";
        return "Booking open.";
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.EventId, out var id))
        {
            EventId = Convert.ToInt32(id);
            LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private Task LoadAsync() => RunBusyAsync(async () =>
    {
        var eventTask = _events.GetEventAsync(EventId);
        var mineTask = _auth.IsSignedIn && IsAttendee ? _bookings.GetMyBookingsAsync() : Task.FromResult<IReadOnlyList<BookingSummary>>([]);
        await Task.WhenAll(eventTask, mineTask);

        Event = eventTask.Result;
        MyBooking = mineTask.Result.FirstOrDefault(b => b.EventId == EventId && b.Status == BookingStatus.Confirmed);
        Title = Event.Title;
    });

    // The backend still decides; this only disables the button for events that can't be booked.
    private bool CanBook() => IsAttendee && Event?.IsBookable == true && MyBooking is null;

    [RelayCommand(CanExecute = nameof(CanBook))]
    private Task BookNowAsync()
    {
        if (!_auth.IsSignedIn) return _navigation.GoToAsync($"//{AppRoutes.Login}");

        return _navigation.GoToAsync(AppRoutes.Booking,
            new Dictionary<string, object> { [NavParams.Event] = Event! });
    }

    [RelayCommand]
    private Task ViewMyBookingAsync() =>
        MyBooking is null ? Task.CompletedTask : _navigation.GoToAsync(AppRoutes.BookingDetails,
            new Dictionary<string, object> { [NavParams.BookingId] = MyBooking.BookingId });

    [RelayCommand(CanExecute = nameof(CanManage))]
    private Task ManageEventAsync() => _navigation.GoToAsync(AppRoutes.EventEditor,
        new Dictionary<string, object> { [NavParams.EventId] = EventId });
}
