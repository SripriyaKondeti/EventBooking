using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.Services.Api;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

public class HomeViewModelTests
{
    [Fact]
    public async Task Shows_booking_summary_and_next_booking()
    {
        var events = Substitute.For<IEventService>();
        events.GetEventsAsync(Arg.Any<EventQuery>()).Returns(new PagedResult<EventSummary>([], 1, 10, 0, 0, false));
        events.GetCategoriesAsync().Returns([new EventCategory(1, "Technology", null, null)]);
        var bookings = Substitute.For<IBookingService>();
        bookings.GetMyBookingsAsync().Returns(
        [
            TestData.Summary(1, BookingDisplayStatus.Upcoming, 20),
            TestData.Summary(2, BookingDisplayStatus.Upcoming, 3),
            TestData.Summary(3, BookingDisplayStatus.Completed, -5),
            TestData.Summary(4, BookingDisplayStatus.Cancelled, 9),
        ]);
        var auth = Substitute.For<IAuthService>();
        auth.IsSignedIn.Returns(true);
        auth.CurrentUser.Returns(new UserInfo(1, "Priya Sharma", "p@example.com", null, UserRole.User));

        var sut = new HomeViewModel(events, bookings, auth, Substitute.For<INavigationService>());
        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal((2, 1, 1), (sut.UpcomingBookings, sut.CompletedBookings, sut.CancelledBookings));
        Assert.Equal(2, sut.NextBooking!.BookingId); // the soonest upcoming one
        Assert.Single(sut.Categories);
        // Featured events have no section of their own any more (they are in Explore Events): not fetched.
        await events.DidNotReceive().GetEventsAsync(Arg.Is<EventQuery>(q => q.IsFeatured == true));
    }

    [Fact]
    public async Task Category_shortcut_opens_explore_filtered()
    {
        var navigation = Substitute.For<INavigationService>();
        var sut = new HomeViewModel(Substitute.For<IEventService>(), Substitute.For<IBookingService>(),
            Substitute.For<IAuthService>(), navigation);

        await sut.OpenCategoryCommand.ExecuteAsync(new EventCategory(3, "Music", null, null));

        await navigation.Received(1).GoToAsync("//explore",
            Arg.Is<IDictionary<string, object>>(d => (int)d[NavParams.CategoryId] == 3));
    }
}

public class ExploreViewModelTests
{
    private sealed class FixedLocalTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.CreateCustomTimeZone("IST", TimeSpan.FromHours(5.5), "IST", "IST");
    }

    // Wednesday 6 Jan 2027, 10:00 in India (UTC+5:30).
    private static readonly DateTimeOffset Wednesday = new(2027, 1, 6, 10, 0, 0, TimeSpan.FromHours(5.5));

    private static ExploreViewModel Create(IEventService? events = null) =>
        new(events ?? Substitute.For<IEventService>(), Substitute.For<INavigationService>(), new FixedLocalTime(Wednesday));

    [Fact]
    public void Venue_filter_wins_over_city()
    {
        var sut = Create();
        sut.SelectedCity = "Hyderabad";
        sut.SelectedVenue = new EventLocation(4, "Hyderabad", "HITEX", "Kondapur", null);

        var q = sut.BuildQuery(1);

        Assert.Equal(4, q.LocationId);
        Assert.Null(q.City);
    }

    [Fact]
    public void Any_entries_are_selected_by_default_and_do_not_filter()
    {
        var sut = Create();

        var q = sut.BuildQuery(1);

        Assert.Same(ExploreViewModel.AnyCategory, sut.SelectedCategory);
        Assert.Equal(ExploreViewModel.AnyCity, sut.SelectedCity);
        Assert.Same(ExploreViewModel.AnyVenue, sut.SelectedVenue);
        Assert.Null(q.CategoryId);
        Assert.Null(q.City);
        Assert.Null(q.LocationId);
    }

    [Fact]
    public async Task Lookups_start_with_any_and_changing_city_resets_a_venue_from_another_city()
    {
        var events = Substitute.For<IEventService>();
        events.GetCategoriesAsync().Returns([new EventCategory(1, "Music", null, null)]);
        events.GetLocationsAsync().Returns([
            new EventLocation(1, "Chennai", "Trade Centre", "Nandambakkam", null),
            new EventLocation(2, "Pune", "Expo Hall", "Baner", null)]);
        events.GetEventsAsync(default!).ReturnsForAnyArgs(new PagedResult<EventSummary>([], 1, 20, 0, 0, false));
        var sut = Create(events);

        await sut.LoadCommand.ExecuteAsync(null);
        sut.SelectedVenue = sut.Venues.Single(v => v.LocationId == 2);
        sut.SelectedCity = "Chennai";

        Assert.Equal(["All Categories", "Music"], sut.Categories.Select(c => c.Name));
        Assert.Equal([ExploreViewModel.AnyCity, "Chennai", "Pune"], sut.Cities);
        Assert.Equal(["All Venues", "Trade Centre"], sut.Venues.Select(v => v.VenueName));
        Assert.Same(ExploreViewModel.AnyVenue, sut.SelectedVenue);
        Assert.Equal("Chennai", sut.BuildQuery(1).City);
    }

    [Fact]
    public void Today_is_the_local_day_in_utc()
    {
        var sut = Create();
        sut.DateRange = DateRangeOption.Today;

        var (from, to) = sut.ResolveDateRange();

        Assert.Equal(new DateTime(2027, 1, 5, 18, 30, 0, DateTimeKind.Utc), from); // midnight IST
        Assert.Equal(new DateTime(2027, 1, 6, 18, 30, 0, DateTimeKind.Utc).AddTicks(-1), to);
    }

    [Fact]
    public void This_weekend_is_saturday_and_sunday()
    {
        var sut = Create();
        sut.DateRange = DateRangeOption.ThisWeekend;

        var (from, to) = sut.ResolveDateRange();

        Assert.Equal(new DateTime(2027, 1, 8, 18, 30, 0, DateTimeKind.Utc), from); // Sat 9 Jan 00:00 IST
        Assert.Equal(new DateTime(2027, 1, 10, 18, 30, 0, DateTimeKind.Utc).AddTicks(-1), to); // end of Sun 10 Jan
    }

    [Fact]
    public async Task Custom_dates_in_the_wrong_order_are_rejected_before_calling_the_api()
    {
        var events = Substitute.For<IEventService>();
        var sut = Create(events);
        sut.DateRange = DateRangeOption.CustomDates;
        sut.CustomFrom = new DateTime(2027, 2, 10);
        sut.CustomTo = new DateTime(2027, 2, 1);

        await sut.SearchCommand.ExecuteAsync(null);

        Assert.Equal("The 'to' date must be on or after the 'from' date.", sut.ErrorMessage);
        await events.DidNotReceiveWithAnyArgs().GetEventsAsync(default!);
    }

    [Fact]
    public async Task Popularity_sort_is_descending_and_paging_replaces_the_rows()
    {
        var events = Substitute.For<IEventService>();
        events.GetCategoriesAsync().Returns([]);
        events.GetLocationsAsync().Returns([]);
        events.GetEventsAsync(Arg.Is<EventQuery>(q => q.Page == 1))
            .Returns(new PagedResult<EventSummary>([Summary(1)], 1, 20, 2, 2, true));
        events.GetEventsAsync(Arg.Is<EventQuery>(q => q.Page == 2))
            .Returns(new PagedResult<EventSummary>([Summary(2)], 2, 20, 2, 2, false));
        var sut = Create(events);
        sut.SortBy = EventSortBy.Popularity;

        await sut.LoadCommand.ExecuteAsync(null);
        await sut.NextPageCommand.ExecuteAsync(null);

        Assert.Equal([2], sut.Events.Select(e => e.EventId));
        Assert.False(sut.HasMore);
        await events.Received().GetEventsAsync(Arg.Is<EventQuery>(q => q.SortBy == EventSortBy.Popularity && q.Descending));
    }

    internal static EventSummary Summary(int id, bool featured = false) => new(
        id, $"Event {id}", null, "Technology", "Hyderabad", "HITEX", DateTime.UtcNow.AddDays(5), DateTime.UtcNow.AddDays(5).AddHours(2),
        100m, 50, 10, EventStatus.Published, featured, false);
}

public class EventDetailsViewModelTests
{
    private static readonly DateTime Now = DateTime.UtcNow;

    [Fact]
    public void Describe_explains_why_booking_is_closed()
    {
        var open = TestData.Event(availableSeats: 50);
        Assert.Equal("Booking open.", EventDetailsViewModel.Describe(open, null, Now));
        Assert.Equal("Hurry, only 3 seats left!", EventDetailsViewModel.Describe(TestData.Event(availableSeats: 3), null, Now));
        Assert.Equal("Sold out.", EventDetailsViewModel.Describe(TestData.Event(availableSeats: 0), null, Now));
        Assert.Equal("This event was cancelled: Rain",
            EventDetailsViewModel.Describe(open with { Status = EventStatus.Cancelled, CancellationReason = "Rain" }, null, Now));
        Assert.Equal("This event has ended.", EventDetailsViewModel.Describe(open with { IsCompleted = true }, null, Now));
        Assert.Equal("This event has started; booking is closed.",
            EventDetailsViewModel.Describe(open with { StartDateTime = Now.AddMinutes(-5) }, null, Now));
        Assert.StartsWith("You're booked: 1 seat, ref",
            EventDetailsViewModel.Describe(open, TestData.Summary(9, BookingDisplayStatus.Upcoming, 10), Now));
    }

    [Fact]
    public async Task Book_now_is_disabled_when_the_user_already_has_a_booking()
    {
        var events = Substitute.For<IEventService>();
        events.GetEventAsync(7).Returns(TestData.Event());
        var bookings = Substitute.For<IBookingService>();
        bookings.GetMyBookingsAsync().Returns([TestData.Summary(9, BookingDisplayStatus.Upcoming, 10)]); // event 7
        var auth = Substitute.For<IAuthService>();
        auth.IsSignedIn.Returns(true);
        var sut = new EventDetailsViewModel(events, bookings, auth, Substitute.For<INavigationService>());

        sut.ApplyQueryAttributes(new Dictionary<string, object> { [NavParams.EventId] = 7 });
        await Task.Yield();
        await sut.LoadCommand.ExecuteAsync(null);

        Assert.True(sut.HasMyBooking);
        Assert.False(sut.BookNowCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(UserRole.Organizer, 2, true)]   // the event's organizer
    [InlineData(UserRole.Organizer, 3, false)]  // another organizer
    [InlineData(UserRole.Admin, 3, true)]
    [InlineData(UserRole.User, 2, false)]
    public async Task Only_the_owner_or_an_admin_can_manage(UserRole role, int userId, bool expected)
    {
        var events = Substitute.For<IEventService>();
        events.GetEventAsync(7).Returns(TestData.Event()); // OrganizerId = 2
        var auth = Substitute.For<IAuthService>();
        auth.CurrentUser.Returns(new UserInfo(userId, "X", "x@example.com", null, role));
        var sut = new EventDetailsViewModel(events, Substitute.For<IBookingService>(), auth, Substitute.For<INavigationService>())
        {
            EventId = 7,
        };

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal(expected, sut.CanManage);
    }
}

public class NotificationsViewModelTests
{
    private static AppNotification Note(int id, bool read, int? bookingId = null, int? eventId = null) =>
        new(id, NotificationType.BookingConfirmed, "Booking confirmed", "…", eventId, bookingId, read, DateTime.UtcNow);

    [Fact]
    public async Task Opening_an_unread_notification_marks_it_read_and_opens_the_booking()
    {
        var service = Substitute.For<INotificationService>();
        service.GetAsync(false, 1, Arg.Any<int>()).Returns(new NotificationPage([Note(1, false, bookingId: 11)], 1, 20, 1, 1, false, 1));
        service.MarkReadAsync(1).Returns(Note(1, true, bookingId: 11));
        var navigation = Substitute.For<INavigationService>();
        var sut = new NotificationsViewModel(service, navigation);
        await sut.LoadCommand.ExecuteAsync(null);

        await sut.OpenCommand.ExecuteAsync(sut.Items[0]);

        Assert.True(sut.Items[0].IsRead);
        Assert.Equal(0, sut.UnreadCount);
        await navigation.Received(1).GoToAsync(AppRoutes.BookingDetails,
            Arg.Is<IDictionary<string, object>>(d => (int)d[NavParams.BookingId] == 11));
    }

    [Fact]
    public async Task Mark_all_read_is_only_possible_with_unread_items()
    {
        var service = Substitute.For<INotificationService>();
        service.GetAsync(false, 1, Arg.Any<int>()).Returns(
            new NotificationPage([Note(1, false)], 1, 20, 1, 1, false, 1),
            new NotificationPage([Note(1, true)], 1, 20, 1, 1, false, 0));
        var sut = new NotificationsViewModel(service, Substitute.For<INavigationService>());
        await sut.LoadCommand.ExecuteAsync(null);
        Assert.True(sut.MarkAllReadCommand.CanExecute(null));

        await sut.MarkAllReadCommand.ExecuteAsync(null);

        await service.Received(1).MarkAllReadAsync();
        Assert.Equal(0, sut.UnreadCount);
        Assert.False(sut.MarkAllReadCommand.CanExecute(null));
        Assert.True(sut.Items[0].IsRead);
    }

    [Fact]
    public async Task Load_failure_shows_the_error()
    {
        var service = Substitute.For<INotificationService>();
        service.GetAsync(default, default, default).ReturnsForAnyArgs<NotificationPage>(_ => throw new ApiException(ApiException.NetworkMessage));
        var sut = new NotificationsViewModel(service, Substitute.For<INavigationService>());

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal(ApiException.NetworkMessage, sut.ErrorMessage);
        Assert.False(sut.IsBusy);
    }
}

public class ProfileViewModelTests
{
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private static readonly UserInfo User = new(1, "Priya Sharma", "p@example.com", null, UserRole.User);

    [Theory]
    [InlineData("P", null, "Enter 2 to 100 characters.")]
    [InlineData(" ", null, "Full name is required.")]
    [InlineData("Priya", "abc", "Enter a valid phone number.")]
    [InlineData("Priya", "+91 98765 43210", null)]
    public void Validates_name_and_phone(string name, string? phone, string? expected)
    {
        var sut = new ProfileViewModel(_auth)
        {
            FullName = name,
            PhoneNumber = phone,
        };
        Assert.Equal(expected, sut.Validate());
    }

    [Fact]
    public async Task Save_sends_trimmed_values_and_leaves_edit_mode()
    {
        _auth.UpdateProfileAsync(Arg.Any<UpdateProfileRequest>()).Returns(User with { FullName = "Priya S" });
        var sut = new ProfileViewModel(_auth)
        {
            IsEditing = true,
            FullName = "  Priya S ",
            PhoneNumber = "  ",
        };

        await sut.SaveCommand.ExecuteAsync(null);

        await _auth.Received(1).UpdateProfileAsync(new UpdateProfileRequest("Priya S", null));
        Assert.False(sut.IsEditing);
        Assert.Equal("Profile saved.", sut.SuccessMessage);
    }
}

public class NotificationBellViewModelTests
{
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly INotificationService _notifications = Substitute.For<INotificationService>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    [Fact]
    public async Task Shows_the_unread_count_and_keeps_it_when_offline()
    {
        _auth.IsSignedIn.Returns(true);
        _notifications.GetUnreadCountAsync().Returns(_ => 4, _ => throw new ApiException("Offline"));
        var sut = new NotificationBellViewModel(_auth, _notifications, _navigation);

        await sut.RefreshCommand.ExecuteAsync(null);
        await sut.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(4, sut.UnreadCount);
    }

    [Fact]
    public async Task Signed_out_shows_no_unread_and_does_not_call_the_api()
    {
        var sut = new NotificationBellViewModel(_auth, _notifications, _navigation) { UnreadCount = 4 };

        await sut.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(0, sut.UnreadCount);
        await _notifications.DidNotReceiveWithAnyArgs().GetUnreadCountAsync();
    }

    [Fact]
    public async Task Opens_notifications()
    {
        await new NotificationBellViewModel(_auth, _notifications, _navigation).OpenCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync("notifications");
    }
}

public class AccountMenuViewModelTests
{
    private static readonly UserInfo User = new(1, "Priya Sharma", "p@example.com", null, UserRole.User);
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private AccountMenuViewModel Create(AccountMenuChoice? choice)
    {
        _auth.CurrentUser.Returns(User);
        _dialogs.ShowAccountMenuAsync(default!).ReturnsForAnyArgs(choice);
        return new AccountMenuViewModel(_auth, _navigation, _dialogs);
    }

    [Theory]
    [InlineData(AccountMenuChoice.Profile, "profile")]
    [InlineData(AccountMenuChoice.ChangePassword, "changepassword")]
    public async Task Opens_the_chosen_page(AccountMenuChoice choice, string route)
    {
        await Create(choice).OpenCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync(route);
        await _auth.DidNotReceive().LogoutAsync();
    }

    [Fact]
    public async Task Closing_the_menu_does_nothing()
    {
        await Create(null).OpenCommand.ExecuteAsync(null);

        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sign_out_asks_first(bool confirmed)
    {
        var sut = Create(AccountMenuChoice.SignOut);
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(confirmed);

        await sut.OpenCommand.ExecuteAsync(null);

        await _auth.Received(confirmed ? 1 : 0).LogoutAsync();
        await _navigation.Received(confirmed ? 1 : 0).GoToAsync("//login");
    }

}

public class ChangePasswordViewModelTests
{
    [Theory]
    [InlineData("", "NewPassw0rd", "NewPassw0rd", "Current password is required.")]
    [InlineData("old", "short", "short", "Use at least 8 characters.")]
    [InlineData("SamePass1", "SamePass1", "SamePass1", "Must be different from your current password.")]
    [InlineData("old", "NewPassw0rd", "Different1", "Passwords do not match.")]
    [InlineData("old", "NewPassw0rd", "", "Please confirm your new password.")]
    [InlineData("old", "NewPassw0rd", "NewPassw0rd", null)]
    public void Validates(string current, string next, string confirm, string? expected)
    {
        var sut = new ChangePasswordViewModel(Substitute.For<IAuthService>(), Substitute.For<INavigationService>(), Substitute.For<IDialogService>())
        {
            CurrentPassword = current,
            NewPassword = next,
            ConfirmPassword = confirm,
        };
        Assert.Equal(expected, sut.Validate());
    }

    [Fact]
    public async Task Wrong_current_password_shows_the_server_message_and_clears_the_field()
    {
        var auth = Substitute.For<IAuthService>();
        auth.ChangePasswordAsync(Arg.Any<ChangePasswordRequest>())
            .Returns(_ => throw new ApiException("The current password is incorrect.", System.Net.HttpStatusCode.BadRequest));
        var sut = new ChangePasswordViewModel(auth, Substitute.For<INavigationService>(), Substitute.For<IDialogService>())
        {
            CurrentPassword = "wrong",
            NewPassword = "NewPassw0rd",
            ConfirmPassword = "NewPassw0rd",
        };

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal("The current password is incorrect.", sut.ErrorMessage);
        Assert.Equal(string.Empty, sut.CurrentPassword);
    }
}

public class AdminViewModelTests
{
    private static AdminUser U(int id, UserRole role = UserRole.User, bool active = true) =>
        new(id, $"User {id}", $"u{id}@example.com", null, role, active, DateTime.UtcNow, null);

    [Fact]
    public async Task Admin_can_not_change_their_own_account()
    {
        var admin = Substitute.For<IAdminService>();
        admin.GetUsersAsync().Returns([U(1, UserRole.Admin)]);
        var dialogs = Substitute.For<IDialogService>();
        var auth = Substitute.For<IAuthService>();
        auth.CurrentUser.Returns(new UserInfo(1, "Admin", "a@example.com", null, UserRole.Admin));
        var sut = new AdminUsersViewModel(admin, dialogs, auth);
        await sut.LoadCommand.ExecuteAsync(null);

        await sut.ManageCommand.ExecuteAsync(sut.Users[0]);

        await dialogs.DidNotReceiveWithAnyArgs().ChooseAsync(default!, default!, default!);
        await admin.DidNotReceiveWithAnyArgs().ChangeRoleAsync(default, default);
    }

    [Fact]
    public async Task Promoting_a_user_updates_the_list()
    {
        var admin = Substitute.For<IAdminService>();
        admin.GetUsersAsync().Returns([U(2)]);
        admin.ChangeRoleAsync(2, UserRole.Organizer).Returns(U(2, UserRole.Organizer));
        var dialogs = Substitute.For<IDialogService>();
        dialogs.ChooseAsync(default!, default!, default!).ReturnsForAnyArgs("Make Organizer");
        var sut = new AdminUsersViewModel(admin, dialogs, Substitute.For<IAuthService>());
        await sut.LoadCommand.ExecuteAsync(null);

        await sut.ManageCommand.ExecuteAsync(sut.Users[0]);

        Assert.Equal(UserRole.Organizer, sut.Users[0].Role);
        Assert.Contains("now Organizer", sut.SuccessMessage);
    }

    [Fact]
    public async Task Category_form_validates_and_adds()
    {
        var admin = Substitute.For<IAdminService>();
        admin.GetCategoriesAsync().Returns([]);
        admin.CreateCategoryAsync(Arg.Any<SaveCategoryRequest>()).Returns(new AdminCategory(9, "Comedy", null, null, true, 0));
        var sut = new AdminCategoriesViewModel(admin, Substitute.For<IDialogService>()) { Name = "C" };

        await sut.SaveCommand.ExecuteAsync(null);
        Assert.Equal("Enter 2 to 100 characters.", sut.Errors["Name"]);

        sut.Name = "Co";
        Assert.Null(sut.Errors["Name"]); // editing the field clears its message

        sut.Name = " Comedy ";
        await sut.SaveCommand.ExecuteAsync(null);

        await admin.Received(1).CreateCategoryAsync(new SaveCategoryRequest("Comedy", null, null));
        Assert.Single(sut.Categories);
        Assert.Equal(string.Empty, sut.Name); // form reset for the next one
    }

    [Fact]
    public async Task Category_form_opens_in_a_popup_and_closes_after_saving()
    {
        var admin = Substitute.For<IAdminService>();
        var existing = new AdminCategory(3, "Music", "Live", "music", true, 2);
        admin.UpdateCategoryAsync(3, Arg.Any<SaveCategoryRequest>()).Returns(existing with { Name = "Live music" });
        var sut = new AdminCategoriesViewModel(admin, Substitute.For<IDialogService>());
        sut.Categories.Add(existing);
        Assert.False(sut.IsFormOpen);

        sut.EditCommand.Execute(existing);
        Assert.True(sut.IsFormOpen);
        Assert.Equal("Edit Music", sut.FormTitle);
        Assert.Equal("Music", sut.Name);

        sut.Name = "Live music";
        await sut.SaveCommand.ExecuteAsync(null);

        Assert.False(sut.IsFormOpen);
        Assert.Equal("Live music", sut.Categories.Single().Name);
        Assert.Equal("Category saved.", sut.SuccessMessage);
    }

    [Fact]
    public async Task Venue_popup_stays_open_on_a_validation_error_and_cancel_clears_it()
    {
        var admin = Substitute.For<IAdminService>();
        var sut = new AdminLocationsViewModel(admin, Substitute.For<IDialogService>());

        sut.NewCommand.Execute(null);
        Assert.True(sut.IsFormOpen);
        Assert.Equal("Add Venue", sut.FormTitle);

        await sut.SaveCommand.ExecuteAsync(null);
        Assert.True(sut.IsFormOpen);
        Assert.Equal(("Venue name is required.", "City is required.", "Address is required."),
            (sut.Errors["VenueName"], sut.Errors["City"], sut.Errors["Address"]));
        Assert.Null(sut.Errors["State"]); // optional

        sut.City = "Pune";
        Assert.Null(sut.Errors["City"]);
        sut.CloseFormCommand.Execute(null);
        Assert.False(sut.IsFormOpen);
        Assert.False(sut.Errors.HasAny);
        Assert.Equal(string.Empty, sut.City);
        await admin.DidNotReceive().CreateLocationAsync(Arg.Any<SaveLocationRequest>());
    }

    [Fact]
    public async Task Duplicate_venue_shows_the_conflict_message()
    {
        var admin = Substitute.For<IAdminService>();
        admin.CreateLocationAsync(Arg.Any<SaveLocationRequest>())
            .Returns<AdminLocation>(_ => throw new ApiException("This venue already exists in that city.", System.Net.HttpStatusCode.Conflict));
        var sut = new AdminLocationsViewModel(admin, Substitute.For<IDialogService>()) { City = "Hyderabad", VenueName = "HITEX", Address = "Kondapur" };

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal("This venue already exists in that city.", sut.ErrorMessage);
        Assert.Empty(sut.Locations);
    }
}

public class DisplayHelperTests
{
    [Theory]
    [InlineData(0, "Free")]
    [InlineData(1250, "₹1,250")]
    [InlineData(99.5, "₹99.50")]
    public void Money(decimal amount, string expected) => Assert.Equal(expected, MoneyConverter.Format(amount));

    [Fact]
    public void Revenue_of_zero_is_an_amount_not_free() => Assert.Equal("₹0", MoneyConverter.FormatAmount(0));

    [Fact]
    public void Chart_bars_use_singular_and_plural_words()
    {
        var bars = ChartBar.From(
            [new CategoryBookingStats(1, "Music", 1, 1, 1, 0m), new CategoryBookingStats(2, "Sports", 2, 3, 5, 500m)],
            MoneyConverter.FormatAmount);

        Assert.Equal("5 seats · 3 bookings · 2 events · ₹500", bars[0].Detail);
        Assert.Equal("1 seat · 1 booking · 1 event · ₹0", bars[1].Detail);
        Assert.Equal(0.2, bars[1].Fraction);
    }

    [Fact]
    public void Enum_names_become_words() =>
        Assert.Equal("Booking Confirmed", EnumToTextConverter.ToText(NotificationType.BookingConfirmed));

    [Fact]
    public void Uploaded_banners_point_at_this_apps_api_host()
    {
        ImageUrlConverter.ApiBaseUri = new Uri("http://10.0.2.2:5087/api/v1/");

        Assert.Equal("http://10.0.2.2:5087/uploads/events/abc.png",
            ImageUrlConverter.Resolve("http://localhost:5087/uploads/events/abc.png"));
        Assert.Equal("https://cdn.example.com/x.jpg", ImageUrlConverter.Resolve("https://cdn.example.com/x.jpg"));
        Assert.Equal(ImageUrlConverter.Placeholder, ImageUrlConverter.Resolve(null));
        Assert.Equal(ImageUrlConverter.Placeholder, ImageUrlConverter.Resolve("not a url"));
    }

    [Fact]
    public void Query_string_skips_empty_values_and_escapes()
    {
        var q = new QueryString().Add("keyword", "rock & roll").Add("city", " ").Add("page", 2).Add("free", true).Add("x", null).ToString();
        Assert.Equal("?keyword=rock%20%26%20roll&page=2&free=true", q);
    }
}

public class AddressTextTests
{
    [Theory]
    [InlineData("Mount Road, Chennai 600089", "Chennai", "Mount Road, Chennai 600089")]
    [InlineData("12 MG Road", "Pune", "12 MG Road, Pune")]
    [InlineData("", "Pune", "Pune")]
    [InlineData("12 MG Road", "", "12 MG Road")]
    public void City_is_added_only_when_the_address_does_not_name_it(string address, string city, string expected) =>
        Assert.Equal(expected, AddressText.Join(address, city));
}

public class BaseViewModelRetryTests
{
    private sealed class TestViewModel : BaseViewModel
    {
        public Task<bool> Run(Exception ex) => RunBusyAsync(() => Task.FromException(ex));
    }

    public static TheoryData<Exception, bool> Errors => new()
    {
        { new ApiException(ApiException.NetworkMessage), true },
        { new ApiException("Server error", System.Net.HttpStatusCode.ServiceUnavailable), true },
        { new ApiException("Not enough seats", System.Net.HttpStatusCode.Conflict), false },
        { new ApiException("Invalid input", System.Net.HttpStatusCode.BadRequest), false },
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public async Task Only_temporary_failures_offer_retry(Exception error, bool canRetry)
    {
        var sut = new TestViewModel();

        await sut.Run(error);

        Assert.Equal(canRetry, sut.CanRetry);
    }

    [Fact]
    public async Task A_validation_message_after_a_network_error_hides_retry()
    {
        var sut = new TestViewModel();
        await sut.Run(new ApiException(ApiException.NetworkMessage));

        sut.ErrorMessage = "Enter your full name.";

        Assert.False(sut.CanRetry);
    }
}

public class AttendeesViewModelTests
{
    private readonly IOrganizerService _organizer = Substitute.For<IOrganizerService>();
    private readonly IBookingService _bookings = Substitute.For<IBookingService>();
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private static readonly Attendee Confirmed = new(11, "EVT-AAA", "Ana Lee", "ana@example.com", null, 2, 500m,
        BookingStatus.Confirmed, DateTime.UtcNow.AddDays(-1), CanCancel: true);

    public AttendeesViewModelTests()
    {
        _organizer.GetEventStatsAsync(7).Returns(new EventStats(7, "Jazz night", 10, 2, 8, 1, 0, 500m));
        _organizer.GetAttendeesAsync(7).Returns([Confirmed]);
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(true);
    }

    private AttendeesViewModel CreateSut(UserRole role)
    {
        _auth.CurrentUser.Returns(new UserInfo(1, "X", "x@example.com", null, role));
        return new AttendeesViewModel(_organizer, _bookings, _auth, _dialogs) { EventId = 7 };
    }

    [Theory]
    [InlineData(UserRole.Admin, true)]
    [InlineData(UserRole.Organizer, false)]
    public void Only_admins_see_the_cancel_action(UserRole role, bool expected) =>
        Assert.Equal(expected, CreateSut(role).IsAdmin);

    [Fact]
    public async Task Admin_cancels_one_booking_with_a_reason_and_the_list_reloads()
    {
        _dialogs.PromptAsync(default!, default!, default!, default!).ReturnsForAnyArgs("  Duplicate  ");
        var sut = CreateSut(UserRole.Admin);

        await sut.CancelBookingCommand.ExecuteAsync(Confirmed);

        await _bookings.Received(1).CancelAsync(11, new CancelBookingRequest("Duplicate"));
        await _organizer.Received(1).GetAttendeesAsync(7);
        Assert.Contains("EVT-AAA", sut.SuccessMessage);
        Assert.False(sut.HasError);
    }

    [Fact]
    public async Task Nothing_is_cancelled_when_the_admin_keeps_the_booking()
    {
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(false);

        await CreateSut(UserRole.Admin).CancelBookingCommand.ExecuteAsync(Confirmed);

        await _bookings.DidNotReceiveWithAnyArgs().CancelAsync(default, default!);
    }

    [Fact]
    public async Task Organizers_and_bookings_that_cannot_be_cancelled_are_ignored()
    {
        await CreateSut(UserRole.Organizer).CancelBookingCommand.ExecuteAsync(Confirmed);
        await CreateSut(UserRole.Admin).CancelBookingCommand.ExecuteAsync(Confirmed with { CanCancel = false });

        await _bookings.DidNotReceiveWithAnyArgs().CancelAsync(default, default!);
        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
    }

    [Fact]
    public async Task A_failed_cancel_keeps_the_error_after_reloading()
    {
        _bookings.CancelAsync(11, Arg.Any<CancelBookingRequest>())
            .Returns<BookingDetails>(_ => throw new InvalidOperationException("The event has already started."));
        var sut = CreateSut(UserRole.Admin);

        await sut.CancelBookingCommand.ExecuteAsync(Confirmed);

        Assert.Equal("The event has already started.", sut.ErrorMessage);
        Assert.Null(sut.SuccessMessage);
        await _organizer.Received(1).GetAttendeesAsync(7);
    }
}

public class ForgotPasswordViewModelTests
{
    private readonly IAuthService _auth = Substitute.For<IAuthService>();

    [Fact]
    public async Task An_invalid_email_is_not_sent()
    {
        var sut = new ForgotPasswordViewModel(_auth, Substitute.For<INavigationService>()) { Email = "not-an-email" };

        await sut.SendCommand.ExecuteAsync(null);

        Assert.Equal("Enter the email address you sign in with.", sut.Errors["Email"]);
        Assert.False(sut.IsSent);
        await _auth.DidNotReceiveWithAnyArgs().RequestPasswordResetAsync(default!);
    }

    [Fact]
    public async Task The_email_from_login_is_prefilled_and_sent_normalized()
    {
        var sut = new ForgotPasswordViewModel(_auth, Substitute.For<INavigationService>());
        sut.ApplyQueryAttributes(new Dictionary<string, object> { [NavParams.Email] = " Ana@Example.com " });

        await sut.SendCommand.ExecuteAsync(null);

        await _auth.Received(1).RequestPasswordResetAsync("ana@example.com");
        Assert.True(sut.IsSent);
    }

    [Fact]
    public async Task A_failure_keeps_the_form_with_the_error()
    {
        _auth.RequestPasswordResetAsync(default!).ReturnsForAnyArgs<Task>(_ => throw new InvalidOperationException("You appear to be offline."));
        var sut = new ForgotPasswordViewModel(_auth, Substitute.For<INavigationService>()) { Email = "ana@example.com" };

        await sut.SendCommand.ExecuteAsync(null);

        Assert.False(sut.IsSent);
        Assert.Equal("You appear to be offline.", sut.ErrorMessage);
    }
}

public class AdminPasswordResetsViewModelTests
{
    private readonly IAdminService _admin = Substitute.For<IAdminService>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    private static readonly PasswordResetRequestItem Ana = new(5, 3, "Ana Lee", "ana@example.com", true,
        PasswordResetStatus.Pending, DateTime.UtcNow.AddHours(-1), null, null);

    public AdminPasswordResetsViewModelTests()
    {
        _admin.GetPasswordResetsAsync(Arg.Any<PasswordResetStatus?>()).Returns([Ana]);
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(true);
    }

    [Fact]
    public async Task Pending_requests_are_shown_by_default()
    {
        var sut = new AdminPasswordResetsViewModel(_admin, _dialogs);

        await sut.LoadCommand.ExecuteAsync(null);

        await _admin.Received(1).GetPasswordResetsAsync(PasswordResetStatus.Pending);
        Assert.Single(sut.Requests);
    }

    [Fact]
    public async Task Resetting_shows_the_temporary_password_once_and_reloads()
    {
        _admin.CompletePasswordResetAsync(5).Returns(new PasswordResetCompleted(Ana with { Status = PasswordResetStatus.Completed }, "Kq7m-Xp4r-Tz9w"));
        var sut = new AdminPasswordResetsViewModel(_admin, _dialogs);

        await sut.CompleteCommand.ExecuteAsync(Ana);

        await _dialogs.Received(1).ShowAlertAsync("Temporary Password", Arg.Is<string>(m => m.Contains("Kq7m-Xp4r-Tz9w")), Arg.Any<string>());
        await _admin.Received(1).GetPasswordResetsAsync(PasswordResetStatus.Pending);
        Assert.Contains("Ana Lee", sut.SuccessMessage);
    }

    [Fact]
    public async Task Nothing_happens_when_the_admin_backs_out()
    {
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(false);
        var sut = new AdminPasswordResetsViewModel(_admin, _dialogs);

        await sut.CompleteCommand.ExecuteAsync(Ana);
        await sut.RejectCommand.ExecuteAsync(Ana);

        await _admin.DidNotReceiveWithAnyArgs().CompletePasswordResetAsync(default);
        await _admin.DidNotReceiveWithAnyArgs().RejectPasswordResetAsync(default);
    }

    [Fact]
    public async Task A_request_another_admin_already_handled_shows_the_error_and_the_fresh_list()
    {
        _admin.CompletePasswordResetAsync(5).Returns<PasswordResetCompleted>(_ => throw new InvalidOperationException("This request was already completed."));
        var sut = new AdminPasswordResetsViewModel(_admin, _dialogs);

        await sut.CompleteCommand.ExecuteAsync(Ana);

        Assert.Equal("This request was already completed.", sut.ErrorMessage);
        await _admin.Received(1).GetPasswordResetsAsync(PasswordResetStatus.Pending);
        await _dialogs.DidNotReceive().ShowAlertAsync("Temporary Password", Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handled_requests_have_no_actions()
    {
        var sut = new AdminPasswordResetsViewModel(_admin, _dialogs);

        await sut.CompleteCommand.ExecuteAsync(Ana with { Status = PasswordResetStatus.Rejected });

        await _dialogs.DidNotReceiveWithAnyArgs().ConfirmAsync(default!, default!, default!, default!);
    }
}

public class RoleHomeTests
{
    [Theory]
    [InlineData(UserRole.User, "//home")]
    [InlineData(UserRole.Organizer, "//organizer")]
    [InlineData(UserRole.Admin, "//admin")]
    [InlineData(null, "//home")]
    public void Each_role_opens_its_own_home(UserRole? role, string expected) =>
        Assert.Equal(expected, AppRoutes.HomeFor(role));

    [Theory]
    [InlineData(UserRole.User, "//home")]
    [InlineData(UserRole.Organizer, "//organizer")]
    [InlineData(UserRole.Admin, "//admin")]
    public async Task Login_opens_the_home_of_the_signed_in_role(UserRole role, string expected)
    {
        var auth = Substitute.For<IAuthService>();
        auth.LoginAsync(Arg.Any<LoginRequest>()).Returns(new UserInfo(1, "X", "x@example.com", null, role));
        var navigation = Substitute.For<INavigationService>();
        var sut = new LoginViewModel(auth, navigation) { Email = "x@example.com", Password = "secret123" };

        await sut.LoginCommand.ExecuteAsync(null);

        await navigation.Received(1).GoToAsync(expected);
    }

    [Theory]
    [InlineData(UserRole.User, true)]
    [InlineData(UserRole.Organizer, false)]
    [InlineData(UserRole.Admin, false)]
    public async Task Only_attendees_get_book_now(UserRole role, bool canBook)
    {
        var events = Substitute.For<IEventService>();
        events.GetEventAsync(7).Returns(TestData.Event());
        var bookings = Substitute.For<IBookingService>();
        bookings.GetMyBookingsAsync().Returns([]);
        var auth = Substitute.For<IAuthService>();
        auth.IsSignedIn.Returns(true);
        auth.CurrentUser.Returns(new UserInfo(5, "X", "x@example.com", null, role));
        var sut = new EventDetailsViewModel(events, bookings, auth, Substitute.For<INavigationService>()) { EventId = 7 };

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal(canBook, sut.IsAttendee);
        Assert.Equal(canBook, sut.BookNowCommand.CanExecute(null));
        await bookings.Received(canBook ? 1 : 0).GetMyBookingsAsync();
    }
}

public class MyEventsViewModelTests
{
    [Fact]
    public async Task Upcoming_events_come_first_and_finished_ones_last()
    {
        var organizer = Substitute.For<IOrganizerService>();
        var soon = TestData.EventSummary(1, DateTime.UtcNow.AddDays(2));
        var later = TestData.EventSummary(2, DateTime.UtcNow.AddDays(9));
        var ended = TestData.EventSummary(3, DateTime.UtcNow.AddDays(-5)) with { IsCompleted = true };
        organizer.GetMyEventsAsync().Returns([ended, later, soon]);
        var sut = new MyEventsViewModel(organizer, Substitute.For<INavigationService>(), Substitute.For<IAuthService>());

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal([1, 2, 3], sut.Events.Select(e => e.EventId));
        Assert.False(sut.IsEmpty);
    }

    [Fact]
    public async Task No_events_shows_the_empty_state()
    {
        var organizer = Substitute.For<IOrganizerService>();
        organizer.GetMyEventsAsync().Returns([]);
        var sut = new MyEventsViewModel(organizer, Substitute.For<INavigationService>(), Substitute.For<IAuthService>());

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.True(sut.IsEmpty);
    }

    [Theory]
    [InlineData(UserRole.Admin, true)]
    [InlineData(UserRole.Organizer, false)]
    public async Task Only_admins_get_a_summary_of_their_own_events(UserRole role, bool expected)
    {
        var organizer = Substitute.For<IOrganizerService>();
        organizer.GetMyEventsAsync().Returns([]);
        organizer.GetDashboardAsync().Returns(new OrganizerDashboard(4, 3, 1, 2, 10, 25, 5000m, [], 75, []));
        var auth = Substitute.For<IAuthService>();
        auth.CurrentUser.Returns(new UserInfo(7, "X", "x@example.com", null, role));
        var sut = new MyEventsViewModel(organizer, Substitute.For<INavigationService>(), auth);

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal(expected, sut.ShowSummary);
        Assert.Equal(expected ? 4 : null, sut.Summary?.TotalEvents);
        await organizer.Received(expected ? 1 : 0).GetDashboardAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task The_organizer_home_shows_the_next_events_and_opens_their_attendees(int count)
    {
        var organizer = Substitute.For<IOrganizerService>();
        var navigation = Substitute.For<INavigationService>();
        var events = Enumerable.Range(1, count).Select(i => TestData.EventSummary(i, DateTime.UtcNow.AddDays(i))).ToList();
        organizer.GetDashboardAsync().Returns(new OrganizerDashboard(5, 5, 0, count, 0, 0, 0m, events, 0, []));
        var sut = new OrganizerDashboardViewModel(organizer, navigation);
        Assert.False(sut.HasNoUpcoming); // nothing flashes up before loading

        await sut.LoadCommand.ExecuteAsync(null);

        Assert.Equal(count == 0, sut.HasNoUpcoming);
        Assert.Equal(events.Take(OrganizerDashboardViewModel.UpcomingCount), sut.UpcomingEvents);
        if (count == 0) return;

        Assert.Equal(0.4, sut.UpcomingEvents[0].BookedFraction, 3); // 60 of 100 seats are free
        await sut.OpenEventCommand.ExecuteAsync(sut.UpcomingEvents[0]);
        await navigation.Received(1).GoToAsync(AppRoutes.Attendees,
            Arg.Is<IDictionary<string, object>>(p => (int)p[NavParams.EventId] == 1));
    }

    [Fact]
    public async Task The_organizer_home_links_to_the_my_events_tab()
    {
        var navigation = Substitute.For<INavigationService>();
        var sut = new OrganizerDashboardViewModel(Substitute.For<IOrganizerService>(), navigation);

        await sut.OpenMyEventsCommand.ExecuteAsync(null);

        await navigation.Received(1).GoToAsync("//myevents");
    }
}
