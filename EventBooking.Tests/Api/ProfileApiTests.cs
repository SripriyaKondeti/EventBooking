using System.Net;
using System.Net.Http.Json;
using EventBooking.Models.DTOs.Auth;
using Microsoft.AspNetCore.Mvc;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// PUT /auth/me and POST /auth/change-password.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class ProfileApiTests(ApiFactory api)
{
    [Fact]
    public async Task Update_profile_changes_name_and_phone()
    {
        var auth = await api.RegisterAsync();
        var client = api.As(auth);

        var response = await client.PutAsJsonAsync("/api/v1/auth/me",
            new UpdateProfileRequest { FullName = "  New Name  ", PhoneNumber = "+91 98765 43210" }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<UserDto>(Json))!;
        Assert.Equal("New Name", updated.FullName);
        Assert.Equal("+91 98765 43210", updated.PhoneNumber);
        Assert.Equal(auth.User.Email, updated.Email);

        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/auth/me", Json);
        Assert.Equal("New Name", me!.FullName);

        // Empty phone removes it.
        var cleared = await client.PutAsJsonAsync("/api/v1/auth/me", new UpdateProfileRequest { FullName = "New Name", PhoneNumber = "" }, Json);
        Assert.Null((await cleared.Content.ReadFromJsonAsync<UserDto>(Json))!.PhoneNumber);
    }

    [Theory]
    [InlineData("A", null)]
    [InlineData("Valid Name", "not-a-phone")]
    public async Task Invalid_profile_returns_400(string fullName, string? phone)
    {
        var client = api.As(await api.RegisterAsync());
        var response = await client.PutAsJsonAsync("/api/v1/auth/me",
            new UpdateProfileRequest { FullName = fullName, PhoneNumber = phone }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Change_password_signs_out_other_sessions_and_returns_new_tokens()
    {
        var first = await api.RegisterAsync();
        var otherDevice = await api.LoginAsync(first.User.Email);
        const string newPassword = "N3w-Passw0rd!";

        var response = await api.As(first).PostAsJsonAsync("/api/v1/auth/change-password",
            new ChangePasswordRequest { CurrentPassword = Password, NewPassword = newPassword }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fresh = (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;

        // Old password no longer works, the new one does.
        var oldLogin = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest { Email = first.User.Email, Password = Password }, Json);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        await api.LoginAsync(first.User.Email, newPassword);

        // Refresh tokens from before the change are dead; the new one works.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(first.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(otherDevice.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(fresh.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Wrong_current_password_returns_400_not_401()
    {
        var auth = await api.RegisterAsync();
        var response = await api.As(auth).PostAsJsonAsync("/api/v1/auth/change-password",
            new ChangePasswordRequest { CurrentPassword = "wrong-password", NewPassword = "N3w-Passw0rd!" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("The current password is incorrect.", (await response.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);
        await api.LoginAsync(auth.User.Email); // unchanged
    }

    [Theory]
    [InlineData(Password)]  // same as the current one
    [InlineData("short")]   // under 8 characters
    public async Task Unacceptable_new_password_returns_400(string newPassword)
    {
        var auth = await api.RegisterAsync();
        var response = await api.As(auth).PostAsJsonAsync("/api/v1/auth/change-password",
            new ChangePasswordRequest { CurrentPassword = Password, NewPassword = newPassword }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("PUT", "/api/v1/auth/me")]
    [InlineData("POST", "/api/v1/auth/change-password")]
    public async Task Profile_endpoints_need_a_token(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().SendAsync(request)).StatusCode);
    }

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        api.Anonymous().PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest { RefreshToken = refreshToken }, Json);
}
