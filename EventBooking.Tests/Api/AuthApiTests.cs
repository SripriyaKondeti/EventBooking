using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class AuthApiTests(ApiFactory api)
{
    [Fact]
    public async Task Register_returns_201_with_tokens_and_the_User_role()
    {
        var auth = await api.RegisterAsync();

        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
        Assert.False(string.IsNullOrEmpty(auth.RefreshToken));
        Assert.Equal(UserRole.User, auth.User.Role);
        Assert.InRange(auth.AccessTokenExpiresAt, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
        Assert.InRange(auth.RefreshTokenExpiresAt, DateTime.UtcNow.AddDays(6.9), DateTime.UtcNow.AddDays(7.1));

        // The token carries the role, so /me works straight away.
        var me = await api.As(auth).GetFromJsonAsync<UserDto>("/api/v1/auth/me", Json);
        Assert.Equal(auth.User.Email, me!.Email);
    }

    [Fact]
    public async Task Register_with_an_existing_email_returns_409_even_with_different_case()
    {
        var first = await api.RegisterAsync();

        var response = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            FullName = "Copy Cat",
            Email = first.User.Email.ToUpperInvariant(),
            Password = Password,
        }, Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json);
        Assert.Equal("This email is already registered.", problem!.Detail);
    }

    [Fact]
    public async Task Register_with_invalid_fields_returns_400_with_a_message_per_field()
    {
        var response = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/register",
            new { fullName = "A", email = "not-an-email", password = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.Contains("FullName", problem!.Errors.Keys);
        Assert.Contains("Email", problem.Errors.Keys);
        Assert.Contains("Password", problem.Errors.Keys);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public async Task Register_checks_the_name_length_without_the_spaces_around_it(int length, bool accepted)
    {
        var response = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/register",
            new { fullName = $"  {new string('a', length)}  ", email = UniqueEmail("name"), password = Password });

        if (accepted)
        {
            Assert.True(response.IsSuccessStatusCode);
            return;
        }

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.Equal("FullName", Assert.Single(problem!.Errors).Key);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_or_unknown_email_returns_the_same_401()
    {
        var user = await api.RegisterAsync();

        var wrongPassword = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest { Email = user.User.Email, Password = "Wrong-password-1" }, Json);
        var unknownEmail = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest { Email = UniqueEmail("nobody"), Password = Password }, Json);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(
            (await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail,
            (await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);
    }

    [Fact]
    public async Task The_admin_account_is_created_at_startup_from_configuration()
    {
        var admin = await api.LoginAdminAsync();
        Assert.Equal(UserRole.Admin, admin.User.Role);
    }

    [Fact]
    public async Task Refresh_rotates_the_refresh_token()
    {
        var auth = await api.RegisterAsync();

        var refreshed = await RefreshAsync(auth.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var next = (await refreshed.Content.ReadFromJsonAsync<AuthResponse>(Json))!;

        Assert.NotEqual(auth.RefreshToken, next.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await api.As(next).GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Reusing_a_rotated_refresh_token_revokes_all_of_the_users_sessions()
    {
        var auth = await api.RegisterAsync();
        var next = (await (await RefreshAsync(auth.RefreshToken)).Content.ReadFromJsonAsync<AuthResponse>(Json))!;

        // Someone replays the old token (e.g. a stolen copy).
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(auth.RefreshToken)).StatusCode);

        // The legitimate newer token is now revoked too, so the thief's session ends as well.
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(next.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var auth = await api.RegisterAsync();

        var logout = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/logout",
            new RefreshTokenRequest { RefreshToken = auth.RefreshToken }, Json);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(auth.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task An_unknown_refresh_token_returns_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync("made-up-token")).StatusCode);
    }

    [Fact]
    public async Task Protected_endpoints_return_401_without_a_token_or_with_a_bad_one()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.As("not.a.jwt").GetAsync("/api/v1/auth/me")).StatusCode);

        var otherKey = CreateToken(userId: 1, "Admin", DateTime.UtcNow.AddMinutes(10),
            "a-completely-different-signing-key-0123456789-xyz");
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.As(otherKey).GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task An_expired_access_token_returns_401_with_invalid_token_so_the_app_can_refresh()
    {
        var user = await api.RegisterAsync();
        var expired = CreateToken(user.User.UserId, "User", DateTime.UtcNow.AddMinutes(-5), SigningKey);

        var response = await api.As(expired).GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("invalid_token", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task A_deactivated_user_cannot_log_in_or_refresh()
    {
        var user = await api.RegisterAsync();
        var admin = await api.LoginAdminAsync();

        var deactivate = await api.As(admin).PutAsJsonAsync($"/api/v1/admin/users/{user.User.UserId}/status",
            new SetUserStatusRequest { IsActive = false }, Json);
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var login = await api.Anonymous().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest { Email = user.User.Email, Password = Password }, Json);
        Assert.Equal(HttpStatusCode.Forbidden, login.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(user.RefreshToken)).StatusCode);
    }

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        api.Anonymous().PostAsJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest { RefreshToken = refreshToken }, Json);

    private static string CreateToken(int userId, string role, DateTime expires, string key) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = expires.AddMinutes(-15),
            NotBefore = expires.AddMinutes(-15),
            Expires = expires,
            Subject = new ClaimsIdentity([new Claim("sub", userId.ToString()), new Claim("role", role)]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });
}
