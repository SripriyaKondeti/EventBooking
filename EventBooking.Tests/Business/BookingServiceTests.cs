using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Business.Services;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace EventBooking.Tests.Business;

public class BookingServiceTests
{
    private readonly IEventRepository _events = Substitute.For<IEventRepository>();
    private readonly IBookingRepository _bookings = Substitute.For<IBookingRepository>();
    private readonly INotificationRepository _notifications = Substitute.For<INotificationRepository>();
    private readonly IBookingReferenceGenerator _references = Substitute.For<IBookingReferenceGenerator>();
    private readonly FakeUnitOfWork _uow = new();
    private readonly ListLogger<BookingService> _log = new();

    private static readonly Actor User = new(Build.UserId, UserRole.User);
    private static readonly Actor OtherUser = new(Build.OtherUserId, UserRole.User);
    private static readonly Actor Admin = new(Build.AdminId, UserRole.Admin);

    public BookingServiceTests()
    {
        _references.Generate(Arg.Any<DateTime>()).Returns("EB-261208-AAAAAA");
    }

    private BookingService CreateSut() =>
        new(_events, _bookings, _notifications, _uow, _references, new FixedTimeProvider(Build.Now), _log);

    // ---------- Create ----------

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Create_rejects_seat_counts_outside_1_to_10(int seats)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = seats }));

        Assert.Contains("between 1 and 10", ex.Message);
        await _events.DidNotReceiveWithAnyArgs().TryReserveSeatsAsync(default, default, default);
    }

    [Fact]
    public async Task Create_rejects_a_second_active_booking_for_the_same_event()
    {
        _bookings.HasActiveBookingAsync(Build.UserId, 7).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = 1 }));

        await _events.DidNotReceiveWithAnyArgs().TryReserveSeatsAsync(default, default, default);
    }

    [Theory]
    [InlineData("missing", typeof(NotFoundException), "not found")]
    [InlineData("draft", typeof(NotFoundException), "not found")]
    [InlineData("cancelled", typeof(ConflictException), "cancelled")]
    [InlineData("started", typeof(ConflictException), "already started")]
    [InlineData("soldout", typeof(ConflictException), "sold out")]
    [InlineData("fewleft", typeof(ConflictException), "Only 2 seats available")]
    public async Task Create_explains_why_seats_could_not_be_reserved(string scenario, Type expected, string message)
    {
        Event? ev = scenario switch
        {
            "missing" => null,
            "draft" => Build.Event(status: EventStatus.Draft),
            "cancelled" => Build.Event(status: EventStatus.Cancelled),
            "started" => Build.Event(startsInDays: -1),
            "soldout" => Build.Event(capacity: 10, bookedSeats: 10),
            _ => Build.Event(capacity: 10, bookedSeats: 8),
        };
        _events.TryReserveSeatsAsync(7, 5, Build.Now).Returns(false);
        _events.GetDetailsAsync(7).Returns(ev);

        var ex = await Assert.ThrowsAnyAsync<BusinessException>(() =>
            CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = 5 }));

        Assert.IsType(expected, ex);
        Assert.Contains(message, ex.Message, StringComparison.OrdinalIgnoreCase);
        _bookings.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Create_books_seats_at_the_current_fee_and_notifies_the_user()
    {
        var ev = Build.Event(fee: 300m);
        _events.TryReserveSeatsAsync(7, 3, Build.Now).Returns(true);
        _events.GetDetailsAsync(7).Returns(ev);

        Booking? saved = null;
        _bookings.Add(Arg.Do<Booking>(b => saved = b));
        IEnumerable<Notification>? sent = null;
        _notifications.AddRange(Arg.Do<IEnumerable<Notification>>(n => sent = n.ToList()));

        var result = await CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = 3 });

        Assert.NotNull(saved);
        Assert.Equal(Build.UserId, saved.UserId);
        Assert.Equal("EB-261208-AAAAAA", saved.BookingReference);
        Assert.Equal(BookingStatus.Confirmed, saved.Status);
        Assert.Equal(3, saved.BookingDetail.SeatCount);
        Assert.Equal(300m, saved.BookingDetail.UnitPrice);

        var notification = Assert.Single(sent!);
        Assert.Equal(NotificationType.BookingConfirmed, notification.Type);
        Assert.Equal(Build.UserId, notification.UserId);

        Assert.Equal(1, _uow.TransactionCount);
        Assert.Equal(1, _uow.SaveCount);
        Assert.Equal("EB-261208-AAAAAA", result.BookingReference);
        Assert.Equal(BookingDisplayStatus.Upcoming, result.DisplayStatus);
        Assert.True(result.CanCancel);
    }

    [Fact]
    public async Task Create_retries_when_a_generated_reference_already_exists()
    {
        _events.TryReserveSeatsAsync(7, 1, Build.Now).Returns(true);
        _events.GetDetailsAsync(7).Returns(Build.Event());
        _references.Generate(Arg.Any<DateTime>()).Returns("EB-261208-TAKEN1", "EB-261208-FREE22");
        _bookings.ReferenceExistsAsync("EB-261208-TAKEN1").Returns(true);

        var result = await CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = 1 });

        Assert.Equal("EB-261208-FREE22", result.BookingReference);
    }

    [Fact]
    public async Task Create_turns_a_duplicate_index_violation_into_a_conflict()
    {
        _events.TryReserveSeatsAsync(7, 1, Build.Now).Returns(true);
        _events.GetDetailsAsync(7).Returns(Build.Event());
        _uow.ThrowOnSave = new DuplicateKeyException("UX_Bookings_User_Event_Active", new Exception());

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = 1 }));

        Assert.Contains("already have a booking", ex.Message);
    }

    [Theory]
    [InlineData(UserRole.Organizer)]
    [InlineData(UserRole.Admin)]
    public async Task Organizers_and_admins_cannot_book(UserRole role)
    {
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateSut().CreateAsync(new Actor(Build.OtherUserId, role), new CreateBookingRequest { EventId = 7, SeatCount = 1 }));

        Assert.Contains("attendee", ex.Message);
        await _events.DidNotReceiveWithAnyArgs().TryReserveSeatsAsync(default, default, default);
    }

    // ---------- Cancel ----------

    [Fact]
    public async Task Cancel_is_forbidden_for_someone_elses_booking()
    {
        _bookings.GetForUpdateAsync(11).Returns(Build.Booking(Build.Event()));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateSut().CancelAsync(11, OtherUser, new CancelBookingRequest()));

        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task Cancel_rejects_an_already_cancelled_booking()
    {
        _bookings.GetForUpdateAsync(11).Returns(Build.Booking(Build.Event(), status: BookingStatus.Cancelled));

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CancelAsync(11, User, new CancelBookingRequest()));
    }

    [Fact]
    public async Task Cancel_is_not_allowed_after_the_event_has_started()
    {
        _bookings.GetForUpdateAsync(11).Returns(Build.Booking(Build.Event(startsInDays: -1)));

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CancelAsync(11, User, new CancelBookingRequest()));

        Assert.Contains("already started", ex.Message);
    }

    [Fact]
    public async Task Cancel_marks_the_booking_cancelled_releases_seats_and_notifies()
    {
        var booking = Build.Booking(Build.Event(bookedSeats: 2), seats: 2);
        _bookings.GetForUpdateAsync(11).Returns(booking);
        _events.ReleaseSeatsAsync(7, 2, Build.Now).Returns(true);
        IEnumerable<Notification>? sent = null;
        _notifications.AddRange(Arg.Do<IEnumerable<Notification>>(n => sent = n.ToList()));

        var result = await CreateSut().CancelAsync(11, User, new CancelBookingRequest { Reason = "  Can't attend  " });

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(Build.Now, booking.CancelledAt);
        Assert.Equal(Build.UserId, booking.CancelledByUserId);
        Assert.Equal("Can't attend", booking.CancellationReason);
        await _events.Received(1).ReleaseSeatsAsync(7, 2, Build.Now);
        Assert.Equal(NotificationType.BookingCancelled, Assert.Single(sent!).Type);

        Assert.Equal(BookingDisplayStatus.Cancelled, result.DisplayStatus);
        Assert.False(result.CanCancel);
    }

    [Fact]
    public async Task Admin_can_cancel_any_booking()
    {
        var booking = Build.Booking(Build.Event(bookedSeats: 2));
        _bookings.GetForUpdateAsync(11).Returns(booking);
        _events.ReleaseSeatsAsync(7, 2, Build.Now).Returns(true);
        IEnumerable<Notification>? sent = null;
        _notifications.AddRange(Arg.Do<IEnumerable<Notification>>(n => sent = n.ToList()));

        await CreateSut().CancelAsync(11, Admin, new CancelBookingRequest());

        Assert.Equal(Build.AdminId, booking.CancelledByUserId);
        var notification = Assert.Single(sent!);
        Assert.Equal(Build.UserId, notification.UserId); // the owner is told, not the admin
        Assert.Contains("administrator", notification.Message);
    }

    [Fact]
    public async Task Cancel_does_not_release_seats_when_someone_else_cancelled_first()
    {
        _bookings.GetForUpdateAsync(11).Returns(Build.Booking(Build.Event(bookedSeats: 2)));
        _uow.ThrowOnSave = new ConcurrencyConflictException(new Exception());

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CancelAsync(11, User, new CancelBookingRequest()));

        await _events.DidNotReceiveWithAnyArgs().ReleaseSeatsAsync(default, default, default);
    }

    // ---------- Logging ----------

    [Fact]
    public async Task Creating_and_cancelling_a_booking_are_logged()
    {
        _events.TryReserveSeatsAsync(7, 3, Build.Now).Returns(true);
        _events.GetDetailsAsync(7).Returns(Build.Event());
        _bookings.GetForUpdateAsync(11).Returns(Build.Booking(Build.Event(bookedSeats: 2)));
        _events.ReleaseSeatsAsync(7, 2, Build.Now).Returns(true);

        await CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = 3 });
        await CreateSut().CancelAsync(11, User, new CancelBookingRequest { Reason = "private reason" });

        Assert.Equal(
            [
                (LogLevel.Information, "Booking EB-261208-AAAAAA created: user 3, event 7, 3 seat(s)"),
                (LogLevel.Information, "Booking EB-261208-REF011 cancelled by user 3"),
            ],
            _log.Entries);
    }

    [Fact]
    public async Task A_failed_booking_is_not_logged_as_created()
    {
        _events.TryReserveSeatsAsync(7, 1, Build.Now).Returns(true);
        _events.GetDetailsAsync(7).Returns(Build.Event());
        _uow.ThrowOnSave = new DuplicateKeyException("UX_Bookings_User_Event_Active", new Exception());

        await Assert.ThrowsAsync<ConflictException>(() =>
            CreateSut().CreateAsync(User, new CreateBookingRequest { EventId = 7, SeatCount = 1 }));

        Assert.Empty(_log.Entries);
    }

    // ---------- View ----------

    [Fact]
    public async Task Organizer_of_the_event_can_view_a_booking()
    {
        _bookings.GetDetailsAsync(11).Returns(Build.Booking(Build.Event()));
        var organizer = new Actor(Build.OrganizerId, UserRole.Organizer);

        var result = await CreateSut().GetByIdAsync(11, organizer);

        Assert.Equal(11, result.BookingId);
    }

    [Fact]
    public async Task Unrelated_user_cannot_view_a_booking()
    {
        _bookings.GetDetailsAsync(11).Returns(Build.Booking(Build.Event()));

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateSut().GetByIdAsync(11, OtherUser));
    }

    [Fact]
    public async Task My_bookings_show_completed_for_past_events()
    {
        _bookings.GetByUserAsync(Build.UserId).Returns(
        [
            Build.Booking(Build.Event(startsInDays: 5), id: 1),
            Build.Booking(Build.Event(startsInDays: -5), id: 2),
            Build.Booking(Build.Event(startsInDays: 5), id: 3, status: BookingStatus.Cancelled),
        ]);

        var result = await CreateSut().GetMyBookingsAsync(User);

        Assert.Equal(
            [BookingDisplayStatus.Upcoming, BookingDisplayStatus.Completed, BookingDisplayStatus.Cancelled],
            result.Select(b => b.DisplayStatus));
    }

    [Fact]
    public void Reference_has_the_documented_format()
    {
        var reference = new BookingReferenceGenerator().Generate(Build.Now);
        Assert.Matches(@"^EB-261208-[A-HJ-NP-Z2-9]{6}$", reference);
    }
}
