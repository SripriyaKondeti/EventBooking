using System.Net;
using System.Net.Http.Json;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.DTOs.Notifications;
using EventBooking.Models.DTOs.Organizer;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// Booking, full-capacity and cancellation scenarios over HTTP.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class BookingApiTests(ApiFactory api)
{
    [Fact]
    public async Task Booking_returns_201_with_a_location_header_and_the_booking()
    {
        var ev = await api.CreateEventAsync(await api.CreateOrganizerAsync());
        var user = api.As(await api.RegisterAsync());

        var response = await BookAsync(user, ev.EventId, 2);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = (await response.Content.ReadFromJsonAsync<BookingDetailsDto>(Json))!;
        Assert.Equal($"/api/v1/bookings/{booking.BookingId}", response.Headers.Location!.AbsolutePath);
        Assert.Equal(200m, booking.TotalAmount);
        Assert.Equal(BookingDisplayStatus.Upcoming, booking.DisplayStatus);
        Assert.True(booking.CanCancel);

        var mine = await user.GetFromJsonAsync<List<BookingSummaryDto>>("/api/v1/bookings", Json);
        Assert.Contains(mine!, b => b.BookingId == booking.BookingId);
    }

    [Fact]
    public async Task Full_capacity_scenario()
    {
        var ev = await api.CreateEventAsync(await api.CreateOrganizerAsync(), capacity: 3);
        var alice = api.As(await api.RegisterAsync("alice"));
        var bob = api.As(await api.RegisterAsync("bob"));
        var carol = api.As(await api.RegisterAsync("carol"));

        // Alice takes 2 of 3 seats.
        var aliceBooking = await ReadAsync<BookingDetailsDto>(await BookAsync(alice, ev.EventId, 2), HttpStatusCode.Created);

        // Bob asks for 2 but only 1 is left.
        var tooMany = await BookAsync(bob, ev.EventId, 2);
        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);
        Assert.Contains("Only 1 seat available", (await tooMany.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);

        // Bob takes the last seat; the event is now full.
        Assert.Equal(HttpStatusCode.Created, (await BookAsync(bob, ev.EventId, 1)).StatusCode);
        var full = (await api.Anonymous().GetFromJsonAsync<EventDetailsDto>($"/api/v1/events/{ev.EventId}", Json))!;
        Assert.Equal(0, full.AvailableSeats);
        Assert.False(full.IsBookable);

        // Carol is told it's sold out.
        var soldOut = await BookAsync(carol, ev.EventId, 1);
        Assert.Equal(HttpStatusCode.Conflict, soldOut.StatusCode);
        Assert.Equal("This event is sold out.", (await soldOut.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);

        // Alice cancels; her 2 seats come back and Carol can book them.
        var cancel = await alice.PostAsJsonAsync($"/api/v1/bookings/{aliceBooking.BookingId}/cancel",
            new CancelBookingRequest { Reason = "Plans changed" }, Json);
        Assert.Equal(BookingStatus.Cancelled, (await ReadAsync<BookingDetailsDto>(cancel, HttpStatusCode.OK)).Status);
        Assert.Equal(HttpStatusCode.Created, (await BookAsync(carol, ev.EventId, 2)).StatusCode);

        var stats = await api.As(await api.LoginAdminAsync())
            .GetFromJsonAsync<Models.DTOs.Organizer.EventStatsDto>($"/api/v1/organizer/events/{ev.EventId}/stats", Json);
        Assert.Equal(3, stats!.BookedSeats);
        Assert.Equal(2, stats.ConfirmedBookings);
        Assert.Equal(1, stats.CancelledBookings);
    }

    [Fact]
    public async Task Booking_the_same_event_twice_returns_409()
    {
        var ev = await api.CreateEventAsync(await api.CreateOrganizerAsync());
        var user = api.As(await api.RegisterAsync());

        Assert.Equal(HttpStatusCode.Created, (await BookAsync(user, ev.EventId, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await BookAsync(user, ev.EventId, 1)).StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Seat_counts_outside_1_to_10_return_400(int seats)
    {
        var user = api.As(await api.RegisterAsync());

        var response = await BookAsync(user, eventId: 1, seats);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.Contains("SeatCount", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Booking_a_missing_or_draft_event_returns_404()
    {
        var draft = await api.CreateEventAsync(await api.CreateOrganizerAsync(), publish: false);
        var user = api.As(await api.RegisterAsync());

        Assert.Equal(HttpStatusCode.NotFound, (await BookAsync(user, draft.EventId, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await BookAsync(user, 999_999, 1)).StatusCode);
    }

    [Fact]
    public async Task Cancellation_rules_owner_only_and_only_once()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);
        var owner = api.As(await api.RegisterAsync("owner"));
        var stranger = api.As(await api.RegisterAsync("stranger"));
        var booking = await ReadAsync<BookingDetailsDto>(await BookAsync(owner, ev.EventId, 1), HttpStatusCode.Created);
        var cancelUrl = $"/api/v1/bookings/{booking.BookingId}/cancel";

        // Someone else can neither see nor cancel it.
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync($"/api/v1/bookings/{booking.BookingId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.PostAsync(cancelUrl, null)).StatusCode);

        // The event's organizer can see it but not cancel it.
        var organizerClient = api.As(organizer);
        Assert.Equal(HttpStatusCode.OK, (await organizerClient.GetAsync($"/api/v1/bookings/{booking.BookingId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await organizerClient.PostAsync(cancelUrl, null)).StatusCode);

        // The owner cancels (the body is optional); a second cancel is a conflict.
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync(cancelUrl, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync(cancelUrl, null)).StatusCode);
    }

    [Fact]
    public async Task Organizers_and_admins_cannot_book_seats()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);

        Assert.Equal(HttpStatusCode.Forbidden, (await BookAsync(api.As(organizer), ev.EventId, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await BookAsync(api.As(await api.LoginAdminAsync()), ev.EventId, 1)).StatusCode);

        var after = (await api.Anonymous().GetFromJsonAsync<EventDetailsDto>($"/api/v1/events/{ev.EventId}", Json))!;
        Assert.Equal(after.Capacity, after.AvailableSeats);
    }

    [Fact]
    public async Task An_admin_can_cancel_a_single_booking_and_the_owner_is_notified()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer, capacity: 5);
        var owner = api.As(await api.RegisterAsync("owner"));
        var other = api.As(await api.RegisterAsync("other"));
        var booking = await ReadAsync<BookingDetailsDto>(await BookAsync(owner, ev.EventId, 2), HttpStatusCode.Created);
        var untouched = await ReadAsync<BookingDetailsDto>(await BookAsync(other, ev.EventId, 1), HttpStatusCode.Created);
        var admin = api.As(await api.LoginAdminAsync());

        // The admin sees the booking as cancellable in the attendee list.
        var attendees = await admin.GetFromJsonAsync<List<AttendeeDto>>(
            $"/api/v1/organizer/events/{ev.EventId}/attendees", Json);
        Assert.True(attendees!.Single(a => a.BookingId == booking.BookingId).CanCancel);

        var response = await admin.PostAsJsonAsync($"/api/v1/bookings/{booking.BookingId}/cancel",
            new CancelBookingRequest { Reason = "Duplicate registration" }, Json);

        var cancelled = await ReadAsync<BookingDetailsDto>(response, HttpStatusCode.OK);
        Assert.Equal(BookingStatus.Cancelled, cancelled.Status);
        Assert.Equal("Duplicate registration", cancelled.CancellationReason);
        Assert.False(cancelled.CanCancel);

        // Only that booking is cancelled, and its 2 seats are back.
        var other1 = await other.GetFromJsonAsync<BookingDetailsDto>($"/api/v1/bookings/{untouched.BookingId}", Json);
        Assert.Equal(BookingStatus.Confirmed, other1!.Status);
        var after = (await api.Anonymous().GetFromJsonAsync<EventDetailsDto>($"/api/v1/events/{ev.EventId}", Json))!;
        Assert.Equal(4, after.AvailableSeats);

        // The owner is told an administrator cancelled it.
        var notes = await owner.GetFromJsonAsync<NotificationPage>("/api/v1/notifications", Json);
        Assert.Contains(notes!.Items, n => n.Type == NotificationType.BookingCancelled
                                           && n.BookingId == booking.BookingId
                                           && n.Message.Contains("administrator"));

        var attendeesAfter = await admin.GetFromJsonAsync<List<AttendeeDto>>(
            $"/api/v1/organizer/events/{ev.EventId}/attendees", Json);
        Assert.False(attendeesAfter!.Single(a => a.BookingId == booking.BookingId).CanCancel);
    }

    [Fact]
    public async Task Cancelling_an_event_cancels_its_bookings_and_closes_booking()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);
        var user = api.As(await api.RegisterAsync());
        var booking = await ReadAsync<BookingDetailsDto>(await BookAsync(user, ev.EventId, 2), HttpStatusCode.Created);

        var tooShort = await api.As(organizer).PostAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}/cancel",
            new CancelEventRequest { Reason = "no" }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);

        var cancel = await api.As(organizer).PostAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}/cancel",
            new CancelEventRequest { Reason = "Venue flooded" }, Json);
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        var after = await user.GetFromJsonAsync<BookingDetailsDto>($"/api/v1/bookings/{booking.BookingId}", Json);
        Assert.Equal(BookingStatus.Cancelled, after!.Status);
        Assert.False(after.CanCancel);

        var rebook = await BookAsync(api.As(await api.RegisterAsync()), ev.EventId, 1);
        Assert.Equal(HttpStatusCode.Conflict, rebook.StatusCode);
    }

    private static Task<HttpResponseMessage> BookAsync(HttpClient client, int eventId, int seats) =>
        client.PostAsJsonAsync("/api/v1/bookings", new CreateBookingRequest { EventId = eventId, SeatCount = seats }, Json);

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }
}
