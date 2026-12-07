using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Shown after a successful booking. Receives <see cref="NavParams.Booking"/> (BookingDetails).</summary>
public partial class BookingConfirmationViewModel : BaseViewModel, IQueryAttributable
{
    private readonly INavigationService _navigation;

    public BookingConfirmationViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        Title = "Booking confirmed";
    }

    [ObservableProperty]
    public partial BookingDetails? Booking { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.Booking, out var value) && value is BookingDetails booking)
        {
            Booking = booking;
        }
    }

    // Absolute routes reset the stack so Back doesn't return to the booking form.
    [RelayCommand]
    private Task DoneAsync() => _navigation.GoToAsync($"//{AppRoutes.Home}");

    [RelayCommand]
    private Task ViewMyBookingsAsync() => _navigation.GoToAsync($"//{AppRoutes.MyBookings}");
}
