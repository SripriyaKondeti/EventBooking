using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>My Bookings with Upcoming / Completed / Cancelled tabs.</summary>
public partial class MyBookingsViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IBookingService _bookings;
    private readonly INavigationService _navigation;
    private IReadOnlyList<BookingSummary> _all = [];

    public MyBookingsViewModel(IBookingService bookings, INavigationService navigation)
    {
        _bookings = bookings;
        _navigation = navigation;
        Title = "My Bookings";
    }

    public IReadOnlyList<BookingDisplayStatus> Filters { get; } = Enum.GetValues<BookingDisplayStatus>();

    public PagedList<BookingSummary> Pager { get; } = new("booking");

    /// <summary>Bookings for the selected tab, on the current page.</summary>
    public ObservableCollection<BookingSummary> Bookings => Pager.Items;

    /// <summary>Filters the selected tab by event, venue, city or booking reference.</summary>
    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial BookingDisplayStatus SelectedFilter { get; set; } = BookingDisplayStatus.Upcoming;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial int UpcomingCount { get; set; }

    [ObservableProperty]
    public partial int CompletedCount { get; set; }

    [ObservableProperty]
    public partial int CancelledCount { get; set; }

    /// <summary>Text for the empty state of the selected tab.</summary>
    public string EmptyText => SelectedFilter switch
    {
        _ when !string.IsNullOrWhiteSpace(SearchText) => "No bookings match your search.",
        BookingDisplayStatus.Upcoming => "No upcoming bookings. Explore events to book your next one.",
        BookingDisplayStatus.Completed => "No completed bookings yet.",
        _ => "No cancelled bookings.",
    };

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.BookingTab, out var tab) && tab is BookingDisplayStatus status) SelectedFilter = status;
        query.Clear(); // only for this visit
    }

    [RelayCommand]
    private void SelectFilter(BookingDisplayStatus filter) => SelectedFilter = filter;

    partial void OnSelectedFilterChanged(BookingDisplayStatus value)
    {
        ApplyFilter(keepPage: false);
    }

    partial void OnSearchTextChanged(string? value) => ApplyFilter(keepPage: false);

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            _all = await _bookings.GetMyBookingsAsync();
            UpcomingCount = _all.Count(b => b.DisplayStatus == BookingDisplayStatus.Upcoming);
            CompletedCount = _all.Count(b => b.DisplayStatus == BookingDisplayStatus.Completed);
            CancelledCount = _all.Count(b => b.DisplayStatus == BookingDisplayStatus.Cancelled);
            ApplyFilter(keepPage: true);
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private Task OpenBookingAsync(BookingSummary? item) =>
        item is null
            ? Task.CompletedTask
            : _navigation.GoToAsync(AppRoutes.BookingDetails,
                new Dictionary<string, object> { [NavParams.BookingId] = item.BookingId });

    private void ApplyFilter(bool keepPage)
    {
        var matches = _all.Where(b => b.DisplayStatus == SelectedFilter);
        if (SearchText?.Trim() is { Length: > 0 } text)
            matches = matches.Where(b => b.EventTitle.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                         b.VenueName.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                         b.City.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                         b.BookingReference.Contains(text, StringComparison.OrdinalIgnoreCase));

        // Upcoming: soonest first. Completed and Cancelled: most recent first.
        matches = SelectedFilter == BookingDisplayStatus.Upcoming
            ? matches.OrderBy(b => b.StartDateTime)
            : matches.OrderByDescending(b => b.StartDateTime);

        Pager.SetSource(matches, keepPage);
        IsEmpty = Pager.TotalCount == 0;
        OnPropertyChanged(nameof(EmptyText));
    }
}
