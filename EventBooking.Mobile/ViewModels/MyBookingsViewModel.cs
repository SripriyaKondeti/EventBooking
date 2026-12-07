using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>My Bookings with Upcoming / Completed / Cancelled tabs.</summary>
public partial class MyBookingsViewModel : BaseViewModel
{
    private readonly IBookingService _bookings;
    private readonly INavigationService _navigation;
    private IReadOnlyList<BookingSummary> _all = [];

    public MyBookingsViewModel(IBookingService bookings, INavigationService navigation)
    {
        _bookings = bookings;
        _navigation = navigation;
        Title = "My bookings";
    }

    public IReadOnlyList<BookingDisplayStatus> Filters { get; } = Enum.GetValues<BookingDisplayStatus>();

    /// <summary>Bookings for the selected tab.</summary>
    public ObservableCollection<BookingSummary> Bookings { get; } = [];

    [ObservableProperty]
    public partial BookingDisplayStatus SelectedFilter { get; set; } = BookingDisplayStatus.Upcoming;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    partial void OnSelectedFilterChanged(BookingDisplayStatus value) => ApplyFilter();

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            _all = await _bookings.GetMyBookingsAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private Task OpenBookingAsync(BookingSummary? item) =>
        item is null
            ? Task.CompletedTask
            : _navigation.GoToAsync(AppRoutes.BookingDetails,
                new Dictionary<string, object> { [NavParams.BookingId] = item.BookingId });

    private void ApplyFilter()
    {
        var matches = _all.Where(b => b.DisplayStatus == SelectedFilter);

        // Upcoming: soonest first. Completed and Cancelled: most recent first.
        matches = SelectedFilter == BookingDisplayStatus.Upcoming
            ? matches.OrderBy(b => b.StartDateTime)
            : matches.OrderByDescending(b => b.StartDateTime);

        Bookings.Clear();
        foreach (var b in matches) Bookings.Add(b);
        IsEmpty = Bookings.Count == 0;
    }
}
