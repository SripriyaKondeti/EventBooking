using System.Net;
using System.Net.Http.Json;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.DTOs.Notifications;
using EventBooking.Models.Enums;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// Forgot password: the request goes to the admins, who set a temporary password.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class PasswordResetApiTests(ApiFactory api)
{
    [Fact]
    public async Task Forgot_password_answers_202_for_known_and_unknown_emails_alike()
    {
        var user = await api.RegisterAsync("forgot");

        var known = await ForgotAsync(user.User.Email);
        var unknown = await ForgotAsync(UniqueEmail("nobody"));

        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.Equal(await known.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task An_invalid_email_is_400()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await ForgotAsync("not-an-email")).StatusCode);
    }

    [Fact]
    public async Task Admin_completes_a_request_and_the_user_signs_in_with_the_temporary_password()
    {
        var user = await api.RegisterAsync("forgot");
        await ForgotAsync(user.User.Email);
        await ForgotAsync(user.User.Email); // a second request while one is pending is ignored

        var admin = api.As(await api.LoginAdminAsync());

        // The admin is notified and sees exactly one pending request for this user.
        var notes = await admin.GetFromJsonAsync<NotificationPage>("/api/v1/notifications?pageSize=50", Json);
        Assert.Contains(notes!.Items, n => n.Type == NotificationType.PasswordResetRequested && n.Message.Contains(user.User.Email));
        var pending = await admin.GetFromJsonAsync<List<PasswordResetRequestDto>>("/api/v1/admin/password-resets?status=Pending", Json);
        var request = Assert.Single(pending!, r => r.UserId == user.User.UserId);

        var response = await admin.PostAsync($"/api/v1/admin/password-resets/{request.PasswordResetRequestId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var completed = (await response.Content.ReadFromJsonAsync<PasswordResetCompletedDto>(Json))!;
        Assert.Equal(PasswordResetStatus.Completed, completed.Request.Status);

        // The old password and the old session stop working; the temporary password works.
        var oldLogin = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest { Email = user.User.Email, Password = Password }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        var refresh = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/refresh",
            new RefreshTokenRequest { RefreshToken = user.RefreshToken }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        var signedIn = await api.LoginAsync(user.User.Email, completed.TemporaryPassword);
        Assert.Equal(user.User.UserId, signedIn.User.UserId);

        // A second completion is a conflict, so no second password is ever issued.
        var again = await admin.PostAsync($"/api/v1/admin/password-resets/{request.PasswordResetRequestId}/complete", null);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Rejecting_keeps_the_password_and_allows_a_new_request()
    {
        var user = await api.RegisterAsync("forgot");
        await ForgotAsync(user.User.Email);
        var admin = api.As(await api.LoginAdminAsync());
        var request = await PendingForAsync(admin, user.User.UserId);

        var response = await admin.PostAsync($"/api/v1/admin/password-resets/{request.PasswordResetRequestId}/reject", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(PasswordResetStatus.Rejected, (await response.Content.ReadFromJsonAsync<PasswordResetRequestDto>(Json))!.Status);
        await api.LoginAsync(user.User.Email); // unchanged password still works

        await ForgotAsync(user.User.Email);
        Assert.NotEqual(request.PasswordResetRequestId, (await PendingForAsync(admin, user.User.UserId)).PasswordResetRequestId);
    }

    [Fact]
    public async Task Only_admins_can_list_or_handle_requests()
    {
        var user = api.As(await api.RegisterAsync());
        var organizer = api.As(await api.CreateOrganizerAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync("/api/v1/admin/password-resets")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await user.GetAsync("/api/v1/admin/password-resets")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await organizer.PostAsync("/api/v1/admin/password-resets/1/complete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await organizer.PostAsync("/api/v1/admin/password-resets/1/reject", null)).StatusCode);
    }

    [Fact]
    public async Task Missing_requests_are_404()
    {
        var admin = api.As(await api.LoginAdminAsync());

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/api/v1/admin/password-resets/999999/complete", null)).StatusCode);
    }

    private Task<HttpResponseMessage> ForgotAsync(string email) =>
        api.Anonymous().PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest { Email = email }, Json);

    private static async Task<PasswordResetRequestDto> PendingForAsync(HttpClient admin, int userId)
    {
        var pending = await admin.GetFromJsonAsync<List<PasswordResetRequestDto>>("/api/v1/admin/password-resets?status=Pending", Json);
        return Assert.Single(pending!, r => r.UserId == userId);
    }
}
