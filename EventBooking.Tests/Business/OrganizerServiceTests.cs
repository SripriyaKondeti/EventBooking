using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Services;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using NSubstitute;

namespace EventBooking.Tests.Business;

public class OrganizerServiceTests
{
    private readonly IEventRepository _events = Substitute.For<IEventRepository>();
    private readonly IBookingRepository _bookings = Substitute.For<IBookingRepository>();
    private readonly ILookupRepository _lookups = Substitute.For<ILookupRepository>();
    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly FakeUnitOfWork _uow = new();
    private readonly EventBooking.Business.Images.IEventImageStore _images = Substitute.For<EventBooking.Business.Images.IEventImageStore>();

    private static readonly Actor Organizer = new(Build.OrganizerId, UserRole.Organizer);
    private static readonly Actor OtherOrganizer = new(99, UserRole.Organizer);
    private static readonly Actor Admin = new(Build.AdminId, UserRole.Admin);

    public OrganizerServiceTests()
    {
        _lookups.IsActiveCategoryAsync(Arg.Any<int>()).Returns(true);
        _lookups.IsActiveLocationAsync(Arg.Any<int>()).Returns(true);
    }

    private readonly ListLogger<OrganizerService> _log = new();

    private OrganizerService CreateSut() =>
        new(_events, _bookings, _lookups, _notifications, _uow, _images, new FixedTimeProvider(Build.Now), _log);

    private static CreateEventRequest NewEvent(int startsInDays = 10, bool publish = true) => new()
    {
        Title = "  Tech Summit  ",
        Description = "A full day of technology talks.",
        CategoryId = 1,
        LocationId = 1,
        // Unspecified kind, as JSON without "Z" arrives.
        StartDateTime = DateTime.SpecifyKind(Build.Now.AddDays(startsInDays), DateTimeKind.Unspecified),
        EndDateTime = DateTime.SpecifyKind(Build.Now.AddDays(startsInDays).AddHours(6), DateTimeKind.Unspecified),
        Capacity = 100,
        Fee = 250m,
        Publish = publish,
    };

    private static UpdateEventRequest Update(Event ev, int? capacity = null, int dayShift = 0, bool publish = true) => new()
    {
        Title = ev.Title,
        Description = ev.Description,
        CategoryId = ev.CategoryId,
        LocationId = ev.LocationId,
        StartDateTime = ev.StartDateTime.AddDays(dayShift),
        EndDateTime = ev.EndDateTime.AddDays(dayShift),
        Capacity = capacity ?? ev.Capacity,
        Fee = ev.Fee,
        Publish = publish,
        RowVersion = Convert.ToBase64String(ev.RowVersion),
    };

    // ---------- Create ----------

    [Fact]
    public async Task Create_rejects_an_event_starting_in_the_past()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateSut().CreateEventAsync(Organizer, NewEvent(startsInDays: -1)));

        Assert.Contains("start in the future", ex.Message);
    }

    [Fact]
    public async Task Create_rejects_an_inactive_category()
    {
        _lookups.IsActiveCategoryAsync(1).Returns(false);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateSut().CreateEventAsync(Organizer, NewEvent()));

        Assert.Contains("category", ex.Message);
    }

    [Theory]
    [InlineData(true, EventStatus.Published)]
    [InlineData(false, EventStatus.Draft)]
    public async Task Create_saves_the_event_for_the_organizer(bool publish, EventStatus expectedStatus)
    {
        Event? added = null;
        _events.Add(Arg.Do<Event>(e => added = e));
        _events.GetDetailsAsync(Arg.Any<int>()).Returns(_ =>
        {
            var reloaded = Build.Event(status: added!.Status);
            reloaded.Title = added.Title;
            return reloaded;
        });

        var result = await CreateSut().CreateEventAsync(Organizer, NewEvent(publish: publish));

        Assert.NotNull(added);
        Assert.Equal(Build.OrganizerId, added.OrganizerId);
        Assert.Equal(expectedStatus, added.Status);
        Assert.Equal("Tech Summit", added.Title); // trimmed
        Assert.Equal(DateTimeKind.Utc, added.StartDateTime.Kind);
        Assert.Equal(1, _uow.SaveCount);
        Assert.Equal(expectedStatus, result.Status);
    }

    // ---------- Update ----------

    [Fact]
    public async Task Update_is_forbidden_for_another_organizers_event()
    {
        var ev = Build.Event();
        _events.GetForUpdateAsync(7).Returns(ev);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateSut().UpdateEventAsync(7, OtherOrganizer, Update(ev)));
    }

    [Fact]
    public async Task Update_keeps_a_category_and_venue_deactivated_after_the_event_was_created()
    {
        var ev = Build.Event();
        _events.GetForUpdateAsync(7).Returns(ev);
        _events.GetDetailsAsync(7).Returns(ev);
        _lookups.IsActiveCategoryAsync(Arg.Any<int>()).Returns(false);
        _lookups.IsActiveLocationAsync(Arg.Any<int>()).Returns(false);

        // Same category and venue: allowed.
        await CreateSut().UpdateEventAsync(7, Organizer, Update(ev));

        // Switching to another (inactive) category: rejected.
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateSut().UpdateEventAsync(7, Organizer, Update(ev) with { CategoryId = ev.CategoryId + 1 }));
        Assert.Equal("Choose a valid category.", ex.Message);
    }

    [Fact]
    public async Task Update_rejects_capacity_below_booked_seats()
    {
        var ev = Build.Event(bookedSeats: 40);
        _events.GetForUpdateAsync(7).Returns(ev);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateSut().UpdateEventAsync(7, Organizer, Update(ev, capacity: 30)));

        Assert.Contains("40 seats already booked", ex.Message);
    }

    [Fact]
    public async Task Update_cannot_move_an_event_with_bookings_back_to_draft()
    {
        var ev = Build.Event(bookedSeats: 5);
        _events.GetForUpdateAsync(7).Returns(ev);

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().UpdateEventAsync(7, Organizer, Update(ev, publish: false)));
    }

    [Fact]
    public async Task Update_cannot_edit_a_cancelled_event()
    {
        var ev = Build.Event(status: EventStatus.Cancelled);
        _events.GetForUpdateAsync(7).Returns(ev);

        await Assert.ThrowsAsync<ConflictException>(() => CreateSut().UpdateEventAsync(7, Organizer, Update(ev)));
    }

    [Fact]
    public async Task Changing_the_date_notifies_attendees_and_checks_the_row_version()
    {
        var ev = Build.Event(bookedSeats: 3);
        var originalRowVersion = ev.RowVersion;
        _events.GetForUpdateAsync(7).Returns(ev);
        _events.GetDetailsAsync(7).Returns(Build.Event());
        _bookings.GetConfirmedUserIdsAsync(7).Returns([3, 4]);
        IEnumerable<Notification>? sent = null;
        _notifications.AddRange(Arg.Do<IEnumerable<Notification>>(n => sent = n.ToList()));

        await CreateSut().UpdateEventAsync(7, Admin, Update(ev, dayShift: 1));

        _events.Received(1).SetOriginalRowVersion(ev, Arg.Is<byte[]>(b => b.SequenceEqual(originalRowVersion)));
        Assert.Equal([3, 4], sent!.Select(n => n.UserId));
        Assert.All(sent!, n => Assert.Equal(NotificationType.EventUpdated, n.Type));
    }

    [Fact]
    public async Task Update_reports_a_concurrent_change_as_a_conflict()
    {
        var ev = Build.Event();
        _events.GetForUpdateAsync(7).Returns(ev);
        _uow.ThrowOnSave = new ConcurrencyConflictException(new Exception());

        await Assert.ThrowsAsync<ConflictException>(() => CreateSut().UpdateEventAsync(7, Organizer, Update(ev)));
    }

    // ---------- Cancel ----------

    [Fact]
    public async Task Cancel_event_cancels_every_confirmed_booking_and_notifies_attendees()
    {
        var ev = Build.Event(bookedSeats: 5);
        var bookings = new List<Booking>
        {
            Build.Booking(ev, id: 1, userId: 3, seats: 2),
            Build.Booking(ev, id: 2, userId: 4, seats: 3),
        };
        _events.GetForUpdateAsync(7).Returns(ev);
        _bookings.GetConfirmedForUpdateByEventAsync(7).Returns(bookings);
        IEnumerable<Notification>? sent = null;
        _notifications.AddRange(Arg.Do<IEnumerable<Notification>>(n => sent = n.ToList()));

        await CreateSut().CancelEventAsync(7, Organizer, new CancelEventRequest { Reason = "Venue unavailable" });

        Assert.Equal(EventStatus.Cancelled, ev.Status);
        Assert.Equal("Venue unavailable", ev.CancellationReason);
        Assert.Equal(0, ev.BookedSeats);
        Assert.All(bookings, b =>
        {
            Assert.Equal(BookingStatus.Cancelled, b.Status);
            Assert.Equal(Build.Now, b.CancelledAt);
        });
        Assert.Equal([3, 4], sent!.Select(n => n.UserId));
        Assert.All(sent!, n => Assert.Equal(NotificationType.EventCancelled, n.Type));
        Assert.Equal(1, _uow.SaveCount);
        Assert.Equal("Event 7 cancelled by user 2, with 2 booking(s)", Assert.Single(_log.Entries).Message);
    }

    [Fact]
    public async Task Cancel_event_is_rejected_once_the_event_has_ended()
    {
        _events.GetForUpdateAsync(7).Returns(Build.Event(startsInDays: -3));

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CancelEventAsync(7, Organizer, new CancelEventRequest { Reason = "Too late now" }));
    }

    // ---------- Dashboard and attendees ----------

    [Fact]
    public async Task Dashboard_counts_events_and_bookings()
    {
        _events.GetByOrganizerAsync(Build.OrganizerId).Returns(
        [
            Build.Event(id: 1, startsInDays: 5),
            Build.Event(id: 2, startsInDays: 20),
            Build.Event(id: 3, status: EventStatus.Draft),
            Build.Event(id: 4, startsInDays: -30), // past
        ]);
        _bookings.GetOrganizerTotalsAsync(Build.OrganizerId).Returns(new OrganizerBookingTotals(6, 14, 3500m));
        _bookings.GetCategoryStatsAsync(Build.OrganizerId).Returns(
            [new CategoryBookingStats(1, "Technology", 4, 6, 14, 3500m)]);

        var dashboard = await CreateSut().GetDashboardAsync(Organizer);

        Assert.Equal(4, dashboard.TotalEvents);
        Assert.Equal(3, dashboard.PublishedEvents);
        Assert.Equal(1, dashboard.DraftEvents);
        Assert.Equal(2, dashboard.UpcomingEvents);
        Assert.Equal(3500m, dashboard.TotalRevenue);
        Assert.Equal([1, 2], dashboard.UpcomingEventList.Select(e => e.EventId));
        Assert.Equal(dashboard.UpcomingEventList.Sum(e => e.AvailableSeats), dashboard.TotalAvailableSeats);
        var category = Assert.Single(dashboard.CategoryStats);
        Assert.Equal(("Technology", 14, 3500m), (category.CategoryName, category.SeatsBooked, category.Revenue));
    }

    [Fact]
    public async Task Attendees_are_only_visible_to_the_events_organizer()
    {
        _events.GetDetailsAsync(7).Returns(Build.Event());

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateSut().GetAttendeesAsync(7, OtherOrganizer));
    }

    [Fact]
    public async Task Stats_count_only_confirmed_bookings_towards_revenue()
    {
        var ev = Build.Event(bookedSeats: 2, fee: 100m);
        _events.GetDetailsAsync(7).Returns(ev);
        _bookings.GetByEventAsync(7).Returns(
        [
            Build.Booking(ev, id: 1, seats: 2),
            Build.Booking(ev, id: 2, seats: 4, status: BookingStatus.Cancelled),
        ]);

        var stats = await CreateSut().GetEventStatsAsync(7, Organizer);

        Assert.Equal(1, stats.ConfirmedBookings);
        Assert.Equal(1, stats.CancelledBookings);
        Assert.Equal(200m, stats.Revenue);
        Assert.Equal(98, stats.AvailableSeats);
    }
}
