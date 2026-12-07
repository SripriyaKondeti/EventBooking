using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Seat selection and confirmation. Receives <see cref="NavParams.Event"/> (EventDetails).</summary>
public partial class BookingViewModel : BaseViewModel, IQueryAttributable
{
    /// Matches CK_BookingDetails_Seats on the server.
    public const int MaxSeatsPerBooking = 10;

    private readonly IBookingService _bookings;
    private readonly INavigationService _navigation;

    public BookingViewModel(IBookingService bookings, INavigationService navigation)
    {
        _bookings = bookings;
        _navigation = navigation;
        Title = "Book seats";
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MaxSeats), nameof(TotalAmount))]
    public partial EventDetails? Event { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalAmount))]
    [NotifyCanExecuteChangedFor(nameof(IncreaseSeatsCommand), nameof(DecreaseSeatsCommand), nameof(ConfirmBookingCommand))]
    public partial int SeatCount { get; set; } = 1;

    /// <summary>Upper limit for the stepper: the per-booking limit or the seats left, whichever is lower.</summary>
    public int MaxSeats => Event is null ? 0 : Math.Clamp(Event.AvailableSeats, 0, MaxSeatsPerBooking);

    public decimal TotalAmount => (Event?.Fee ?? 0m) * SeatCount;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.Event, out var value) && value is EventDetails details)
        {
            Event = details;
        }
    }

    partial void OnEventChanged(EventDetails? value)
    {
        SeatCount = MaxSeats > 0 ? 1 : 0;
        ConfirmBookingCommand.NotifyCanExecuteChanged();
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
            ErrorMessage = $"Choose between 1 and {MaxSeats} seats.";
            return;
        }

        BookingDetails? booking = null;
        var ok = await RunBusyAsync(async () =>
            booking = await _bookings.CreateAsync(new CreateBookingRequest(Event!.EventId, SeatCount)));

        if (ok && booking is not null)
        {
            await _navigation.GoToAsync(AppRoutes.BookingConfirmation,
                new Dictionary<string, object> { [NavParams.Booking] = booking });
        }
    }
}
