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

    private readonly INavigationService _navigation;

    public BookingDetailsViewModel(IBookingService bookings, IDialogService dialogs, INavigationService navigation)
    {
        _bookings = bookings;
        _dialogs = dialogs;
        _navigation = navigation;
        Title = "Booking Details";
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

    /// <summary>Why the booking can't be cancelled, shown instead of the button.</summary>
    public string CancelRuleText => Booking switch
    {
        null => string.Empty,
        { Status: BookingStatus.Cancelled } => "This booking is cancelled.",
        { CanCancel: false } => "Bookings can only be cancelled before the event starts.",
        _ => "You can cancel until the event starts. Your seats will be released.",
    };

    partial void OnBookingChanged(BookingDetails? value) => OnPropertyChanged(nameof(CancelRuleText));

    [RelayCommand]
    private Task ViewEventAsync() =>
        Booking is null ? Task.CompletedTask : _navigation.GoToAsync(AppRoutes.EventDetails,
            new Dictionary<string, object> { [NavParams.EventId] = Booking.EventId });

    private bool CanCancel() => Booking?.CanCancel == true;

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private async Task CancelBookingAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Cancel booking",
            $"Cancel booking {Booking!.BookingReference}? Your {Helpers.Plural.Of(Booking.SeatCount, "seat")} will be released.",
            accept: "Cancel booking",
            cancel: "Keep it");
        if (!confirmed) return;

        // The reason is optional; null or empty is fine.
        var reason = await _dialogs.PromptAsync("Reason (optional)", "Why are you cancelling? You can leave this empty.",
            accept: "Continue", cancel: "Skip");
        reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (reason is { Length: > 500 }) reason = reason[..500];

        var ok = await RunBusyAsync(async () =>
            Booking = await _bookings.CancelAsync(BookingId, new CancelBookingRequest(reason)));

        if (ok) SuccessMessage = "Your booking has been cancelled and the seats released.";
        else
        {
            // e.g. the event started meanwhile: show the current state, keep the reason visible.
            var message = ErrorMessage;
            await LoadAsync();
            ErrorMessage ??= message;
        }
    }
}
