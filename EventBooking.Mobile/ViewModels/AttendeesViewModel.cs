using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Seat statistics and attendee list for one event. Receives <see cref="NavParams.EventId"/>.
/// Admins can also cancel a single attendee's booking from here.
/// </summary>
public partial class AttendeesViewModel : BaseViewModel, IQueryAttributable
{
    private const int MaxReasonLength = 500;
    private const string AllStatuses = "All Statuses";

    private readonly IOrganizerService _organizer;
    private readonly IBookingService _bookings;
    private readonly IAuthService _auth;
    private readonly IDialogService _dialogs;
    private IReadOnlyList<Attendee> _all = [];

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

    public PagedList<Attendee> Pager { get; } = new("attendee");

    /// <summary>Double-click a column header to sort; see Controls/SortHeader.</summary>
    public TableSort Sort => field ??= new(() => ApplyFilter(keepPage: false));

    private static readonly Dictionary<string, Func<Attendee, object?>> SortColumns = new()
    {
        ["Name"] = a => a.FullName,
        ["Contact"] = a => a.Email,
        ["Reference"] = a => a.BookingReference,
        ["Seats"] = a => a.SeatCount,
        ["Amount"] = a => a.TotalAmount,
        ["Status"] = a => GlobalSearch.Text(a.Status),
    };

    /// <summary>The attendees on the current page.</summary>
    public ObservableCollection<Attendee> Attendees => Pager.Items;

    /// <summary>"All Statuses" plus each booking status.</summary>
    public IReadOnlyList<string> StatusOptions { get; } = [AllStatuses, .. Enum.GetNames<BookingStatus>()];

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial string? SelectedStatus { get; set; } = AllStatuses;

    public string EmptyText => _all.Count == 0 ? "No one has booked this event yet." : "No attendees match these filters.";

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

    partial void OnSearchTextChanged(string? value) => ApplyFilter(keepPage: false);
    partial void OnSelectedStatusChanged(string? value) => ApplyFilter(keepPage: false);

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

            // Confirmed first, then newest booking first.
            _all = attendeesTask.Result.OrderBy(a => a.Status).ThenByDescending(a => a.BookedAt).ToList();
            ApplyFilter(keepPage: true);
        });
        IsRefreshing = false;
    }

    private void ApplyFilter(bool keepPage)
    {
        var terms = GlobalSearch.Terms(SearchText);
        IEnumerable<Attendee> matches = _all.Where(a => GlobalSearch.Matches(terms,
            a.FullName, a.Email, a.PhoneNumber, a.BookingReference, GlobalSearch.Number(a.SeatCount), GlobalSearch.Amount(a.TotalAmount),
            GlobalSearch.Text(a.Status), GlobalSearch.Date(a.BookedAt)));
        if (Enum.TryParse<BookingStatus>(SelectedStatus, out var status))
            matches = matches.Where(a => a.Status == status);

        Pager.SetSource(Sort.Apply(matches, SortColumns), keepPage);
        IsEmpty = Pager.TotalCount == 0;
        OnPropertyChanged(nameof(EmptyText));
    }

    /// <summary>Admin only: cancels one attendee's booking, frees its seats and notifies the attendee.</summary>
    [RelayCommand]
    private async Task CancelBookingAsync(Attendee? attendee)
    {
        if (attendee is not { CanCancel: true } || !IsAdmin) return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Cancel Booking",
            $"Cancel booking {attendee.BookingReference} for {attendee.FullName}? " +
            $"Their {Helpers.Plural.Of(attendee.SeatCount, "seat")} will be released and they will be notified.",
            accept: "Cancel Booking",
            cancel: "Keep It");
        if (!confirmed) return;

        var reason = await _dialogs.PromptAsync("Reason (Optional)",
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
