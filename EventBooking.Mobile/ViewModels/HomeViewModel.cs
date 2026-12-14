using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Home dashboard: greeting, the user's booking summary and next booking, unread notifications,
/// category shortcuts, featured events and upcoming events.
/// </summary>
public partial class HomeViewModel : BaseViewModel
{
    public const int FeaturedCount = 5;
    public const int UpcomingCount = 10;

    private readonly IEventService _events;
    private readonly IBookingService _bookings;
    private readonly INotificationService _notifications;
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public HomeViewModel(IEventService events, IBookingService bookings, INotificationService notifications,
        IAuthService auth, INavigationService navigation)
    {
        _events = events;
        _bookings = bookings;
        _notifications = notifications;
        _auth = auth;
        _navigation = navigation;
        Title = "Home";
    }

    public ObservableCollection<EventSummary> FeaturedEvents { get; } = [];
    public ObservableCollection<EventSummary> UpcomingEvents { get; } = [];
    public ObservableCollection<EventCategory> Categories { get; } = [];

    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome";

    [ObservableProperty]
    public partial int UpcomingBookings { get; set; }

    [ObservableProperty]
    public partial int CompletedBookings { get; set; }

    [ObservableProperty]
    public partial int CancelledBookings { get; set; }

    /// <summary>The soonest upcoming booking, or null.</summary>
    [ObservableProperty]
    public partial BookingSummary? NextBooking { get; set; }

    [ObservableProperty]
    public partial int UnreadNotifications { get; set; }

    [ObservableProperty]
    public partial bool HasFeatured { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            Greeting = _auth.CurrentUser is { } user ? $"Hi, {user.FullName.Split(' ')[0]}" : "Welcome";

            var featuredTask = _events.GetEventsAsync(new EventQuery { IsFeatured = true, PageSize = FeaturedCount });
            var upcomingTask = _events.GetEventsAsync(new EventQuery { PageSize = UpcomingCount });
            var categoriesTask = _events.GetCategoriesAsync();
            var bookingsTask = _auth.IsSignedIn ? _bookings.GetMyBookingsAsync() : Task.FromResult<IReadOnlyList<BookingSummary>>([]);
            var unreadTask = _auth.IsSignedIn ? _notifications.GetUnreadCountAsync() : Task.FromResult(0);
            await Task.WhenAll(featuredTask, upcomingTask, categoriesTask, bookingsTask, unreadTask);

            Replace(FeaturedEvents, featuredTask.Result.Items);
            Replace(UpcomingEvents, upcomingTask.Result.Items);
            Replace(Categories, categoriesTask.Result);
            HasFeatured = FeaturedEvents.Count > 0;

            var bookings = bookingsTask.Result;
            UpcomingBookings = bookings.Count(b => b.DisplayStatus == BookingDisplayStatus.Upcoming);
            CompletedBookings = bookings.Count(b => b.DisplayStatus == BookingDisplayStatus.Completed);
            CancelledBookings = bookings.Count(b => b.DisplayStatus == BookingDisplayStatus.Cancelled);
            NextBooking = bookings
                .Where(b => b.DisplayStatus == BookingDisplayStatus.Upcoming)
                .OrderBy(b => b.StartDateTime)
                .FirstOrDefault();
            UnreadNotifications = unreadTask.Result;

            IsEmpty = UpcomingEvents.Count == 0 && FeaturedEvents.Count == 0;
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private Task OpenEventAsync(EventSummary? item) =>
        item is null ? Task.CompletedTask : _navigation.GoToAsync(AppRoutes.EventDetails,
            new Dictionary<string, object> { [NavParams.EventId] = item.EventId });

    [RelayCommand]
    private Task OpenCategoryAsync(EventCategory? category) =>
        category is null ? Task.CompletedTask : _navigation.GoToAsync($"//{AppRoutes.Explore}",
            new Dictionary<string, object> { [NavParams.CategoryId] = category.CategoryId });

    [RelayCommand]
    private Task OpenNextBookingAsync() =>
        NextBooking is null ? Task.CompletedTask : _navigation.GoToAsync(AppRoutes.BookingDetails,
            new Dictionary<string, object> { [NavParams.BookingId] = NextBooking.BookingId });

    [RelayCommand]
    private Task OpenMyBookingsAsync() => _navigation.GoToAsync($"//{AppRoutes.MyBookings}");

    [RelayCommand]
    private Task OpenNotificationsAsync() => _navigation.GoToAsync(AppRoutes.Notifications);

    [RelayCommand]
    private Task ExploreAllAsync() => _navigation.GoToAsync($"//{AppRoutes.Explore}");

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear();
        foreach (var item in items) target.Add(item);
    }
}
