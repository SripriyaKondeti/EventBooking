using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.Services.Api;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Seat selection, review and confirmation. Receives <see cref="NavParams.Event"/> (EventDetails).
/// The seat limit shown here is a hint; the API checks availability again inside a transaction.
/// </summary>
public partial class BookingViewModel : BaseViewModel, IQueryAttributable
{
    /// Matches CK_BookingDetails_Seats on the server.
    public const int MaxSeatsPerBooking = 10;

    private readonly IBookingService _bookings;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IEventService _events;

    public BookingViewModel(IBookingService bookings, INavigationService navigation, IDialogService dialogs, IEventService events)
    {
        _bookings = bookings;
        _navigation = navigation;
        _dialogs = dialogs;
        _events = events;
        Title = "Book Seats";
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MaxSeats), nameof(TotalAmount), nameof(TotalText))]
    public partial EventDetails? Event { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalAmount), nameof(TotalText))]
    [NotifyCanExecuteChangedFor(nameof(IncreaseSeatsCommand), nameof(DecreaseSeatsCommand), nameof(ConfirmBookingCommand))]
    public partial int SeatCount { get; set; } = 1;

    /// <summary>Upper limit for the stepper: the per-booking limit or the seats left, whichever is lower.</summary>
    public int MaxSeats => Event is null ? 0 : Math.Clamp(Event.AvailableSeats, 0, MaxSeatsPerBooking);

    public decimal TotalAmount => (Event?.Fee ?? 0m) * SeatCount;

    public string TotalText => MoneyConverter.Format(TotalAmount);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.Event, out var value) && value is EventDetails details)
        {
            Event = details;
        }
    }

    partial void OnEventChanged(EventDetails? value)
    {
        SeatCount = MaxSeats > 0 ? Math.Clamp(SeatCount, 1, MaxSeats) : 0;
        ConfirmBookingCommand.NotifyCanExecuteChanged();
        IncreaseSeatsCommand.NotifyCanExecuteChanged();
    }

    private bool CanIncrease() => SeatCount < MaxSeats;
    private bool CanDecrease() => SeatCount > 1;

    [RelayCommand(CanExecute = nameof(CanIncrease))]
    private void IncreaseSeats() => SeatCount++;

    [RelayCommand(CanExecute = nameof(CanDecrease))]
    private void DecreaseSeats() => SeatCount--;

    private bool CanConfirm() => Event is not null && SeatCount >= 1 && SeatCount <= MaxSeats;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private async Task ConfirmBookingAsync()
    {
        if (!CanConfirm())
        {
            ErrorMessage = MaxSeats == 0 ? "This event is sold out." : $"Choose between 1 and {MaxSeats} seats.";
            return;
        }

        // Review step before anything is booked.
        var ok = await _dialogs.ConfirmAsync("Confirm booking",
            $"{Event!.Title}\n{Helpers.Plural.Of(SeatCount, "seat")} · {TotalText}", accept: "Book now", cancel: "Back");
        if (!ok) return;

        BookingDetails? booking = null;
        var conflict = false;
        await RunBusyAsync(async () =>
        {
            try
            {
                booking = await _bookings.CreateAsync(new CreateBookingRequest(Event.EventId, SeatCount));
            }
            catch (ApiException ex) when (ex.IsConflict)
            {
                conflict = true; // sold out, not enough seats, already booked, started...
                throw;
            }
        });

        if (booking is not null)
        {
            await _navigation.GoToAsync(AppRoutes.BookingConfirmation,
                new Dictionary<string, object> { [NavParams.Booking] = booking });
            return;
        }

        // Someone else took the seats in the meantime: show the real availability now.
        if (conflict)
            await RefreshEventAsync();
    }

    /// <summary>Reloads seats from the server, keeping the error message visible.</summary>
    [RelayCommand]
    private async Task RefreshEventAsync()
    {
        if (Event is null) return;
        var message = ErrorMessage;
        try
        {
            Event = await _events.GetEventAsync(Event.EventId);
        }
        catch (ApiException)
        {
            // Keep the old numbers; the message already explains the problem.
        }
        ErrorMessage = message;
    }
}
