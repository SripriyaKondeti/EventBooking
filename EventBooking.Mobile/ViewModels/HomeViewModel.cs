using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Home of a user. Dashboard: booking summary, next booking and category shortcuts;
/// featured events and upcoming events are sections of their own.
/// </summary>
public partial class HomeViewModel : SectionedHomeViewModel
{
    public const int FeaturedCount = 10;
    public const int UpcomingCount = 10;
    public const int SuggestedCount = 2;

    private readonly IEventService _events;
    private readonly IBookingService _bookings;
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public HomeViewModel(IEventService events, IBookingService bookings,
        IAuthService auth, INavigationService navigation)
    {
        _events = events;
        _bookings = bookings;
        _auth = auth;
        _navigation = navigation;
        Title = "Home";
    }

    public override string LinksTitle => "My Bookings";
    public override string LinksIcon => "ic_ticket.png";
    public override string DetailTitle => "Featured";
    public override string DetailIcon => "ic_star.png";
    public override string? ExtraTitle => "Upcoming Events";
    public override string ExtraIcon => "ic_clock.png";
    // The only link; Explore Events has a row of its own below it. The rest open from the bell and Account.
    public override IReadOnlyList<ManagementLink> Links => field ??= [new(LinksTitle, LinksIcon, OpenMyBookingsCommand)];
    public override ManagementLink? StandaloneLink => field ??= new("Explore Events", "ic_search.png", ExploreAllCommand);

    public ObservableCollection<EventSummary> FeaturedEvents { get; } = [];
    public ObservableCollection<EventSummary> UpcomingEvents { get; } = [];
    public ObservableCollection<EventCategory> Categories { get; } = [];

    /// <summary>Dashboard: the soonest events the user has not booked yet.</summary>
    public ObservableCollection<EventSummary> SuggestedEvents { get; } = [];

    [ObservableProperty]
    public partial bool HasSuggestions { get; set; }

    [ObservableProperty]
    public partial int UpcomingBookings { get; set; }

    [ObservableProperty]
    public partial int CompletedBookings { get; set; }

    [ObservableProperty]
    public partial int CancelledBookings { get; set; }

    /// <summary>The soonest upcoming booking, or null.</summary>
    [ObservableProperty]
    public partial BookingSummary? NextBooking { get; set; }

    /// <summary>Set after loading, so the "none" texts do not flash up first.</summary>
    [ObservableProperty]
    public partial bool HasNoFeatured { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            var featuredTask = _events.GetEventsAsync(new EventQuery { IsFeatured = true, PageSize = FeaturedCount });
            var upcomingTask = _events.GetEventsAsync(new EventQuery { PageSize = UpcomingCount });
            var categoriesTask = _events.GetCategoriesAsync();
            var bookingsTask = _auth.IsSignedIn ? _bookings.GetMyBookingsAsync() : Task.FromResult<IReadOnlyList<BookingSummary>>([]);
            await Task.WhenAll(featuredTask, upcomingTask, categoriesTask, bookingsTask);

            FeaturedEvents.SyncWith(featuredTask.Result.Items);
            UpcomingEvents.SyncWith(upcomingTask.Result.Items);
            Categories.SyncWith(categoriesTask.Result);
            HasNoFeatured = FeaturedEvents.Count == 0;

            var bookings = bookingsTask.Result;
            var booked = bookings.Where(b => b.Status == BookingStatus.Confirmed).Select(b => b.EventId).ToHashSet();
            SuggestedEvents.SyncWith(UpcomingEvents.Where(e => !booked.Contains(e.EventId) && !e.IsSoldOut).Take(SuggestedCount));
            HasSuggestions = SuggestedEvents.Count > 0;
            UpcomingBookings = bookings.Count(b => b.DisplayStatus == BookingDisplayStatus.Upcoming);
            CompletedBookings = bookings.Count(b => b.DisplayStatus == BookingDisplayStatus.Completed);
            CancelledBookings = bookings.Count(b => b.DisplayStatus == BookingDisplayStatus.Cancelled);
            NextBooking = bookings
                .Where(b => b.DisplayStatus == BookingDisplayStatus.Upcoming)
                .OrderBy(b => b.StartDateTime)
                .FirstOrDefault();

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

    /// <summary>A booking card on the dashboard: opens My Bookings on that tab.</summary>
    [RelayCommand]
    private Task OpenBookingsTabAsync(BookingDisplayStatus tab) => _navigation.GoToAsync($"//{AppRoutes.MyBookings}",
        new Dictionary<string, object> { [NavParams.BookingTab] = tab });

    [RelayCommand]
    private Task OpenMyBookingsAsync() => _navigation.GoToAsync($"//{AppRoutes.MyBookings}");

    [RelayCommand]
    private Task ExploreAllAsync() => _navigation.GoToAsync($"//{AppRoutes.Explore}");
}
