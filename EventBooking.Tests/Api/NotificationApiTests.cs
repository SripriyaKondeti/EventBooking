using System.Net;
using System.Net.Http.Json;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.DTOs.Notifications;
using EventBooking.Models.Enums;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// GET /notifications, mark one read, mark all read.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class NotificationApiTests(ApiFactory api)
{
    [Fact]
    public async Task Booking_creates_an_unread_notification_that_can_be_marked_read()
    {
        var ev = await api.CreateEventAsync(await api.CreateOrganizerAsync());
        var user = api.As(await api.RegisterAsync());
        await BookAsync(user, ev.EventId);

        var page = await GetAsync(user);
        var notification = Assert.Single(page.Items);
        Assert.Equal(NotificationType.BookingConfirmed, notification.Type);
        Assert.Equal(ev.EventId, notification.EventId);
        Assert.False(notification.IsRead);
        Assert.Equal(1, page.UnreadCount);
        Assert.Equal(1, page.TotalCount);

        var read = await user.PostAsync($"/api/v1/notifications/{notification.NotificationId}/read", null);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.True((await read.Content.ReadFromJsonAsync<NotificationDto>(Json))!.IsRead);

        // Calling it again is fine.
        var again = await user.PostAsync($"/api/v1/notifications/{notification.NotificationId}/read", null);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);

        Assert.Equal(0, (await GetAsync(user)).UnreadCount);
    }

    [Fact]
    public async Task Read_all_marks_every_notification_and_unreadOnly_filters()
    {
        var organizer = await api.CreateOrganizerAsync();
        var first = await api.CreateEventAsync(organizer);
        var second = await api.CreateEventAsync(organizer);
        var user = api.As(await api.RegisterAsync());

        var booking = await BookAsync(user, first.EventId);
        await BookAsync(user, second.EventId);
        (await user.PostAsJsonAsync($"/api/v1/bookings/{booking.BookingId}/cancel",
            new CancelBookingRequest { Reason = "Plans changed" }, Json)).EnsureSuccessStatusCode();

        var all = await GetAsync(user);
        Assert.Equal(3, all.TotalCount);
        Assert.Equal(3, all.UnreadCount);
        Assert.Equal(NotificationType.BookingCancelled, all.Items[0].Type); // newest first

        var paged = await GetAsync(user, "?pageSize=2&page=2");
        Assert.Single(paged.Items);
        Assert.False(paged.HasNextPage);

        var readAll = await user.PostAsync("/api/v1/notifications/read-all", null);
        Assert.Equal(HttpStatusCode.NoContent, readAll.StatusCode);

        var unread = await GetAsync(user, "?unreadOnly=true");
        Assert.Empty(unread.Items);
        Assert.Equal(0, unread.UnreadCount);
        Assert.Equal(3, (await GetAsync(user)).TotalCount);
    }

    [Fact]
    public async Task Organizer_cancelling_an_event_notifies_attendees()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);
        var user = api.As(await api.RegisterAsync());
        await BookAsync(user, ev.EventId);

        (await api.As(organizer).PostAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}/cancel",
            new { reason = "Venue unavailable" }, Json)).EnsureSuccessStatusCode();

        var latest = (await GetAsync(user)).Items[0];
        Assert.Equal(NotificationType.EventCancelled, latest.Type);
        Assert.Contains("Venue unavailable", latest.Message);
    }

    [Fact]
    public async Task Someone_elses_notification_returns_404()
    {
        var ev = await api.CreateEventAsync(await api.CreateOrganizerAsync());
        var owner = api.As(await api.RegisterAsync());
        await BookAsync(owner, ev.EventId);
        var id = (await GetAsync(owner)).Items[0].NotificationId;

        var stranger = api.As(await api.RegisterAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/v1/notifications/{id}/read", null)).StatusCode);
        Assert.Empty((await GetAsync(stranger)).Items);

        // Still unread for the owner.
        Assert.Equal(1, (await GetAsync(owner)).UnreadCount);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.PostAsync("/api/v1/notifications/999999/read", null)).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/v1/notifications")]
    [InlineData("POST", "/api/v1/notifications/1/read")]
    [InlineData("POST", "/api/v1/notifications/read-all")]
    public async Task Notifications_need_a_token(string method, string url)
    {
        var response = await api.Anonymous().SendAsync(new HttpRequestMessage(new HttpMethod(method), url));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("?pageSize=51")]
    [InlineData("?page=0")]
    public async Task Invalid_paging_returns_400(string query)
    {
        var user = api.As(await api.RegisterAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"/api/v1/notifications{query}")).StatusCode);
    }

    private static async Task<NotificationPage> GetAsync(HttpClient client, string query = "") =>
        (await client.GetFromJsonAsync<NotificationPage>($"/api/v1/notifications{query}", Json))!;

    private static async Task<BookingDetailsDto> BookAsync(HttpClient client, int eventId)
    {
        var response = await client.PostAsJsonAsync("/api/v1/bookings",
            new CreateBookingRequest { EventId = eventId, SeatCount = 1 }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BookingDetailsDto>(Json))!;
    }
}
