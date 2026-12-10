using System.Net;
using System.Net.Http.Json;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Enums;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// Which role may call which endpoint group.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class RoleAccessApiTests(ApiFactory api)
{
    [Theory]
    [InlineData("/api/v1/events")]
    [InlineData("/api/v1/lookups/categories")]
    [InlineData("/api/v1/lookups/locations")]
    public async Task Public_endpoints_work_without_a_token(string url)
    {
        Assert.Equal(HttpStatusCode.OK, (await api.Anonymous().GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/bookings")]
    [InlineData("/api/v1/organizer/dashboard")]
    [InlineData("/api/v1/admin/users")]
    public async Task Protected_endpoints_return_401_for_anonymous_callers(string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task A_User_can_book_but_cannot_use_organizer_or_admin_endpoints()
    {
        var user = api.As(await api.RegisterAsync());

        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/v1/bookings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/v1/organizer/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await user.PostAsJsonAsync("/api/v1/organizer/events", NewEvent(), Json)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/v1/admin/users")).StatusCode);
    }

    [Fact]
    public async Task An_Organizer_can_manage_events_but_not_users()
    {
        var organizer = api.As(await api.CreateOrganizerAsync());

        Assert.Equal(HttpStatusCode.OK, (await organizer.GetAsync("/api/v1/organizer/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await organizer.GetAsync("/api/v1/admin/users")).StatusCode);
    }

    [Fact]
    public async Task An_Admin_can_use_admin_and_organizer_endpoints()
    {
        var admin = api.As(await api.LoginAdminAsync());

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/organizer/dashboard")).StatusCode);
    }

    [Fact]
    public async Task An_organizer_cannot_edit_or_cancel_another_organizers_event_but_an_admin_can()
    {
        var owner = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(owner);
        var other = api.As(await api.CreateOrganizerAsync());

        var stats = await other.GetAsync($"/api/v1/organizer/events/{ev.EventId}/stats");
        var cancel = await other.PostAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}/cancel",
            new CancelEventRequest { Reason = "Not my event" }, Json);
        Assert.Equal(HttpStatusCode.Forbidden, stats.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, cancel.StatusCode);

        var admin = api.As(await api.LoginAdminAsync());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/v1/organizer/events/{ev.EventId}/stats")).StatusCode);
    }

    [Fact]
    public async Task Promoting_a_user_signs_them_out_so_the_next_login_carries_the_new_role()
    {
        var user = await api.RegisterAsync();
        var admin = api.As(await api.LoginAdminAsync());

        var promote = await admin.PutAsJsonAsync($"/api/v1/admin/users/{user.User.UserId}/role",
            new ChangeUserRoleRequest { Role = UserRole.Organizer }, Json);
        Assert.Equal(HttpStatusCode.OK, promote.StatusCode);
        Assert.Equal(UserRole.Organizer, (await promote.Content.ReadFromJsonAsync<AdminUserDto>(Json))!.Role);

        // The old refresh token no longer works...
        var refresh = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/refresh",
            new RefreshTokenRequest { RefreshToken = user.RefreshToken }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        // ...and a new login gets an Organizer token.
        var again = await api.LoginAsync(user.User.Email);
        Assert.Equal(UserRole.Organizer, again.User.Role);
        Assert.Equal(HttpStatusCode.OK, (await api.As(again).GetAsync("/api/v1/organizer/dashboard")).StatusCode);
    }

    [Fact]
    public async Task An_admin_cannot_demote_themselves()
    {
        var admin = await api.LoginAdminAsync();

        var response = await api.As(admin).PutAsJsonAsync($"/api/v1/admin/users/{admin.User.UserId}/role",
            new ChangeUserRoleRequest { Role = UserRole.User }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Changing_a_role_with_a_missing_or_unknown_value_returns_400()
    {
        var user = await api.RegisterAsync();
        var admin = api.As(await api.LoginAdminAsync());

        var missing = await admin.PutAsJsonAsync($"/api/v1/admin/users/{user.User.UserId}/role", new { });
        var unknown = await admin.PutAsJsonAsync($"/api/v1/admin/users/{user.User.UserId}/role", new { role = "SuperUser" });

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
    }
}
