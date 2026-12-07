using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>One booking, with cancel. Receives <see cref="NavParams.BookingId"/>.</summary>
public partial class BookingDetailsViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IBookingService _bookings;
    private readonly IDialogService _dialogs;

    public BookingDetailsViewModel(IBookingService bookings, IDialogService dialogs)
    {
        _bookings = bookings;
        _dialogs = dialogs;
        Title = "Booking details";
    }

    [ObservableProperty]
    public partial int BookingId { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelBookingCommand))]
    public partial BookingDetails? Booking { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.BookingId, out var id))
        {
            BookingId = Convert.ToInt32(id);
            LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private Task LoadAsync() => RunBusyAsync(async () =>
        Booking = await _bookings.GetAsync(BookingId));

    private bool CanCancel() => Booking?.CanCancel == true;

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private async Task CancelBookingAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Cancel booking",
            $"Cancel booking {Booking!.BookingReference}? Your {Booking.SeatCount} seat(s) will be released.",
            accept: "Cancel booking",
            cancel: "Keep it");
        if (!confirmed) return;

        var ok = await RunBusyAsync(async () =>
            Booking = await _bookings.CancelAsync(BookingId, new CancelBookingRequest(null)));

        if (ok) await _dialogs.ShowAlertAsync("Booking cancelled", "Your booking has been cancelled.");
    }
}
