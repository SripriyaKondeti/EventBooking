using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

/// <summary>Search, filters and paging of the organizer and user tables, and the links on their homes.</summary>
public class PagedTableTests
{
    private readonly IOrganizerService _organizer = Substitute.For<IOrganizerService>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private async Task<MyEventsViewModel> LoadEventsAsync(int count)
    {
        _organizer.GetMyEventsAsync().Returns(Enumerable.Range(1, count)
            .Select(i => TestData.EventSummary(i, DateTime.UtcNow.AddDays(i)) with
            {
                Title = $"Event {i}",
                Status = i == 1 ? EventStatus.Draft : EventStatus.Published,
            }).ToList());
        var sut = new MyEventsViewModel(_organizer, _navigation, Substitute.For<IAuthService>());
        await sut.LoadCommand.ExecuteAsync(null);
        return sut;
    }

    [Fact]
    public async Task Pages_replace_each_other_and_stop_at_the_ends()
    {
        var sut = await LoadEventsAsync(9);
        Assert.Equal((7, "Page 1 of 2", "9 events"), (sut.Events.Count, sut.Pager.PageLabel, sut.Pager.ResultsSummary));
        Assert.False(sut.Pager.CanGoPrevious);

        sut.Pager.NextPageCommand.Execute(null);
        sut.Pager.NextPageCommand.Execute(null);
        Assert.Equal([8, 9], sut.Events.Select(e => e.EventId));
        Assert.False(sut.Pager.CanGoNext);
    }

    [Fact]
    public async Task Reloading_keeps_the_page_but_a_filter_starts_at_page_one()
    {
        var sut = await LoadEventsAsync(9);
        sut.Pager.NextPageCommand.Execute(null);

        await sut.LoadCommand.ExecuteAsync(null);
        Assert.Equal(2, sut.Pager.CurrentPage);

        sut.SelectedStatus = "Published";
        Assert.Equal((1, 8), (sut.Pager.CurrentPage, sut.Pager.TotalCount));
    }

    [Fact]
    public async Task A_search_without_matches_says_so()
    {
        var sut = await LoadEventsAsync(2);

        // Global search: words can match different fields (category, city), in any case.
        sut.SearchText = " MUSIC  hyderabad ";
        Assert.Equal([1, 2], sut.Events.Select(e => e.EventId).Order());

        sut.SearchText = "music pune";
        Assert.True(sut.ShowEmptyState);

        sut.SearchText = "nothing";
        Assert.True(sut.ShowEmptyState);
        Assert.Equal("No events match these filters.", sut.EmptyText);
    }

    [Fact]
    public async Task Bookings_are_searched_within_the_selected_tab()
    {
        var bookings = Substitute.For<IBookingService>();
        bookings.GetMyBookingsAsync().Returns(
        [
            TestData.Summary(1, BookingDisplayStatus.Upcoming, 3) with { EventTitle = "Jazz night" },
            TestData.Summary(2, BookingDisplayStatus.Upcoming, 5) with { EventTitle = "Marathon" },
            TestData.Summary(3, BookingDisplayStatus.Completed, -5) with { EventTitle = "Jazz brunch" },
        ]);
        var sut = new MyBookingsViewModel(bookings, _navigation) { SearchText = "jazz" };

        await sut.LoadCommand.ExecuteAsync(null);
        Assert.Equal([1], sut.Bookings.Select(b => b.BookingId));

        sut.SelectedFilter = BookingDisplayStatus.Completed;
        Assert.Equal([3], sut.Bookings.Select(b => b.BookingId));
    }

    [Fact]
    public async Task Attendees_filter_by_status()
    {
        var ana = new Attendee(1, "EVT-A", "Ana", "ana@example.com", null, 1, 10m, BookingStatus.Confirmed, DateTime.UtcNow, true);
        _organizer.GetEventStatsAsync(7).Returns(new EventStats(7, "Jazz", 10, 1, 9, 1, 1, 10m));
        _organizer.GetAttendeesAsync(7).Returns([ana, ana with { BookingId = 2, Status = BookingStatus.Cancelled }]);
        var sut = new AttendeesViewModel(_organizer, Substitute.For<IBookingService>(), Substitute.For<IAuthService>(), Substitute.For<IDialogService>()) { EventId = 7 };
        await sut.LoadCommand.ExecuteAsync(null);

        sut.SelectedStatus = "Cancelled";

        Assert.Equal([2], sut.Attendees.Select(a => a.BookingId));
    }

    [Fact]
    public void Home_links_open_in_place_and_every_link_navigates()
    {
        var home = new OrganizerDashboardViewModel(_organizer, _navigation);

        home.ToggleLinksCommand.Execute(null);
        Assert.True(home.IsLinksExpanded && home.IsDashboardSelected); // the content does not change

        foreach (var link in home.Links) link.OpenCommand.Execute(null);
        _navigation.ReceivedWithAnyArgs(home.Links.Count).GoToAsync(default!);
    }

    [Fact]
    public void User_sidebar_opens_my_bookings_directly()
    {
        var home = new HomeViewModel(Substitute.For<IEventService>(), Substitute.For<IBookingService>(), Substitute.For<IAuthService>(), _navigation);

        home.ToggleLinksCommand.Execute(null);

        Assert.False(home.IsLinksExpanded || home.HasLinkGroup);
        _navigation.Received(1).GoToAsync("//mybookings");
    }

    [Fact]
    public async Task User_dashboard_suggests_only_events_not_booked_yet()
    {
        var first = TestData.EventSummary(1, DateTime.UtcNow.AddDays(1));
        var events = Substitute.For<IEventService>();
        events.GetCategoriesAsync().Returns([]);
        events.GetEventsAsync(Arg.Any<EventQuery>()).Returns(new PagedResult<EventSummary>(
            [first, first with { EventId = 2 }, first with { EventId = 3, AvailableSeats = 0 }, first with { EventId = 4 }, first with { EventId = 5 }], 1, 10, 5, 1, false));
        var bookings = Substitute.For<IBookingService>();
        bookings.GetMyBookingsAsync().Returns([TestData.Summary(9, BookingDisplayStatus.Upcoming, 1) with { EventId = 1, Status = BookingStatus.Confirmed }]);
        var auth = Substitute.For<IAuthService>();
        auth.IsSignedIn.Returns(true);
        var sut = new HomeViewModel(events, bookings, auth, _navigation);

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal([2, 4], sut.SuggestedEvents.Select(e => e.EventId)); // 1 is booked, 3 is sold out
        Assert.True(sut.HasSuggestions);
    }

    [Fact]
    public async Task Dashboard_booking_card_opens_that_tab()
    {
        var home = new HomeViewModel(Substitute.For<IEventService>(), Substitute.For<IBookingService>(), Substitute.For<IAuthService>(), _navigation);
        await home.OpenBookingsTabCommand.ExecuteAsync(BookingDisplayStatus.Cancelled);
        await _navigation.Received(1).GoToAsync("//mybookings",
            Arg.Is<IDictionary<string, object>>(d => (BookingDisplayStatus)d[NavParams.BookingTab] == BookingDisplayStatus.Cancelled));

        var page = new MyBookingsViewModel(Substitute.For<IBookingService>(), _navigation);
        page.ApplyQueryAttributes(new Dictionary<string, object> { [NavParams.BookingTab] = BookingDisplayStatus.Cancelled });
        Assert.Equal(BookingDisplayStatus.Cancelled, page.SelectedFilter);
    }

    [Theory]
    [InlineData(1, "1 seat")]
    [InlineData(0, "0 seats")]
    [InlineData(3, "3 seats")]
    public void Counts_read_naturally(int count, string expected) =>
        Assert.Equal(expected, EventBooking.Mobile.Helpers.Plural.Of(count, "seat"));

    [Theory]
    [InlineData(0, "Sold Out")]
    [InlineData(1, "Only 1 Left")]
    [InlineData(10, "Only 10 Left")]
    [InlineData(11, null)]
    public void Seats_are_mentioned_only_when_few_are_left(int available, string? expected) =>
        Assert.Equal(expected, (TestData.EventSummary(1, DateTime.UtcNow) with { AvailableSeats = available }).SeatsNote);

    [Fact]
    public void User_sidebar_has_only_the_dashboard()
    {
        var sut = new HomeViewModel(Substitute.For<IEventService>(), Substitute.For<IBookingService>(), Substitute.For<IAuthService>(), _navigation);

        // Featured and upcoming events are in Explore Events, not sections of their own.
        Assert.Equal((null, null, false, false), (sut.DetailTitle, sut.ExtraTitle, sut.HasDetail, sut.HasExtra));
        Assert.True(sut.IsDashboardSelected);
    }

    [Fact]
    public void Organizer_sidebar_shows_one_section_at_a_time()
    {
        var sut = new OrganizerDashboardViewModel(_organizer, _navigation);
        (bool Dashboard, bool Statistics) Shown() => (sut.IsDashboardSelected, sut.IsDetailSelected);

        Assert.Equal(("Statistics by Category", true, false), (sut.DetailTitle, sut.HasDetail, sut.HasExtra));
        Assert.Equal((true, false), Shown());
        sut.ShowDetailCommand.Execute(null);
        Assert.Equal((false, true), Shown());
        sut.ShowDashboardCommand.Execute(null);
        Assert.Equal((true, false), Shown());
    }

    [Fact]
    public async Task Admin_events_next_page_replaces_the_rows()
    {
        var admin = Substitute.For<IAdminService>();
        admin.GetLocationsAsync().Returns([]);
        admin.GetEventsAsync(Arg.Is<AdminEventQuery>(q => q.Page == 1))
            .Returns(new PagedResult<EventSummary>([TestData.EventSummary(1, DateTime.UtcNow)], 1, 7, 8, 2, true));
        admin.GetEventsAsync(Arg.Is<AdminEventQuery>(q => q.Page == 2))
            .Returns(new PagedResult<EventSummary>([TestData.EventSummary(8, DateTime.UtcNow)], 2, 7, 8, 2, false));
        var sut = new AdminEventsViewModel(admin, _navigation, Substitute.For<IDialogService>());

        await sut.LoadCommand.ExecuteAsync(null);
        await sut.NextPageCommand.ExecuteAsync(null);

        Assert.Equal([8], sut.Events.Select(e => e.EventId));
    }

    [Fact]
    public async Task Admin_events_sort_is_done_by_the_api_from_page_one()
    {
        var admin = Substitute.For<IAdminService>();
        admin.GetLocationsAsync().Returns([]);
        admin.GetEventsAsync(Arg.Any<AdminEventQuery>())
            .Returns(new PagedResult<EventSummary>([TestData.EventSummary(1, DateTime.UtcNow)], 1, 7, 1, 1, false));
        var sut = new AdminEventsViewModel(admin, _navigation, Substitute.For<IDialogService>());
        await sut.LoadCommand.ExecuteAsync(null);
        await admin.Received(1).GetEventsAsync(Arg.Is<AdminEventQuery>(q => q.SortBy == null)); // default order

        sut.Sort.Toggle("Title");
        await admin.Received(1).GetEventsAsync(Arg.Is<AdminEventQuery>(q => q.SortBy == AdminEventSortBy.Title && !q.Descending && q.Page == 1));

        sut.Sort.Toggle("Title");
        await admin.Received(1).GetEventsAsync(Arg.Is<AdminEventQuery>(q => q.SortBy == AdminEventSortBy.Title && q.Descending));
    }

    [Fact]
    public async Task My_events_sort_by_a_column_and_reverse_on_the_next_double_click()
    {
        var sut = await LoadEventsAsync(3);

        sut.Sort.Toggle("Date");
        var ascending = sut.Pager.Items.Select(e => e.EventId).ToList();
        sut.Sort.Toggle("Date");
        var descending = sut.Pager.Items.Select(e => e.EventId).ToList();

        Assert.Equal(ascending.AsEnumerable().Reverse(), descending);
        Assert.Equal(sut.Pager.Items.OrderByDescending(e => e.StartDateTime).Select(e => e.EventId), descending);
    }

    [Fact]
    public async Task Home_reload_touches_only_the_rows_that_changed()
    {
        var events = Substitute.For<IEventService>();
        events.GetCategoriesAsync().Returns([]);
        var first = TestData.EventSummary(1, DateTime.UtcNow.AddDays(1));
        EventSummary[] rows = [first, first with { EventId = 2 }, first with { EventId = 3 }];
        events.GetEventsAsync(Arg.Any<EventQuery>()).Returns(_ => new PagedResult<EventSummary>(rows, 1, 10, rows.Length, 1, false));
        var sut = new HomeViewModel(events, Substitute.For<IBookingService>(), Substitute.For<IAuthService>(), _navigation);
        await sut.LoadCommand.ExecuteAsync(null);
        var changes = 0;
        sut.UpcomingEvents.CollectionChanged += (_, _) => changes++;

        await sut.LoadCommand.ExecuteAsync(null);
        Assert.Equal(0, changes);

        rows = [first, first with { EventId = 4 }];
        await sut.LoadCommand.ExecuteAsync(null);
        Assert.Equal([1, 4], sut.UpcomingEvents.Select(e => e.EventId));
        Assert.Equal(2, changes); // one replaced, one removed
    }

    [Fact]
    public async Task Admin_dashboard_shows_waiting_resets_and_the_next_events()
    {
        var admin = Substitute.For<IAdminService>();
        var events = Substitute.For<IEventService>();
        var next = TestData.EventSummary(3, DateTime.UtcNow.AddDays(1));
        admin.GetDashboardAsync().Returns(new AdminDashboard(9, 9, 2, 6, 5, 1, 0, 4, 0, 0, 0m, []));
        admin.GetPasswordResetsAsync(PasswordResetStatus.Pending).Returns(
            [new PasswordResetRequestItem(1, 2, "Ana", "ana@example.com", true, PasswordResetStatus.Pending, DateTime.UtcNow, null, null)]);
        events.GetEventsAsync(Arg.Any<EventQuery>()).Returns(new PagedResult<EventSummary>([next], 1, 4, 1, 1, false));
        var sut = new AdminDashboardViewModel(admin, events, _navigation);

        await sut.LoadCommand.ExecuteAsync(null);
        await sut.OpenEventCommand.ExecuteAsync(next);

        Assert.Equal((1, true, false), (sut.PendingResets, sut.HasPendingResets, sut.HasNoUpcoming));
        Assert.Equal([3], sut.UpcomingEvents.Select(e => e.EventId));
        Assert.Equal("Events (5 Published, 1 Draft)", sut.Dashboard!.EventsLabel);
        await _navigation.Received(1).GoToAsync(AppRoutes.Attendees, Arg.Is<IDictionary<string, object>>(p => (int)p[NavParams.EventId] == 3));
    }

    [Fact]
    public void Admin_sidebar_reaches_my_events_and_explore()
    {
        var sut = new AdminDashboardViewModel(Substitute.For<IAdminService>(), Substitute.For<IEventService>(), _navigation);

        foreach (var link in sut.Links) link.OpenCommand.Execute(null);

        _navigation.Received(1).GoToAsync("//myevents");
        _navigation.Received(1).GoToAsync("//explore");
        _navigation.ReceivedWithAnyArgs(sut.Links.Count).GoToAsync(default!);
    }
}
