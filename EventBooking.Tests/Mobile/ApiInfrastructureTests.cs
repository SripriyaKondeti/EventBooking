using System.Net;
using System.Net.Http.Json;
using System.Text;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services.Api;
using EventBooking.Mobile.Services.Auth;

namespace EventBooking.Tests.Mobile;

/// <summary>Answers HTTP requests with a function, and records what was sent.</summary>
internal sealed class FakeHttp(Func<HttpRequestMessage, string?, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<(HttpMethod Method, string Path, string? Auth, string? Body)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
        lock (Requests)
            Requests.Add((request.Method, request.RequestUri!.PathAndQuery, request.Headers.Authorization?.Parameter, body));
        await Task.Yield();
        return respond(request, body);
    }

    public static HttpResponseMessage Json(HttpStatusCode status, object body) =>
        new(status) { Content = JsonContent.Create(body, options: ApiClient.Json) };

    public static HttpResponseMessage Problem(HttpStatusCode status, string? detail, object? errors = null) =>
        new(status)
        {
            Content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(new { title = "Server title", status = (int)status, detail, errors }),
                Encoding.UTF8, "application/problem+json"),
        };
}

public class ApiClientTests
{
    private static ApiClient Client(Func<HttpRequestMessage, string?, HttpResponseMessage> respond) =>
        new(new HttpClient(new FakeHttp(respond)) { BaseAddress = new Uri("http://api.test/api/v1/") });

    [Fact]
    public async Task Problem_detail_becomes_the_message()
    {
        var api = Client((_, _) => FakeHttp.Problem(HttpStatusCode.Conflict, "This event is sold out."));

        var ex = await Assert.ThrowsAsync<ApiException>(() => api.GetAsync<object>("events/1"));

        Assert.Equal("This event is sold out.", ex.Message);
        Assert.True(ex.IsConflict);
    }

    [Fact]
    public async Task Validation_errors_are_listed()
    {
        var api = Client((_, _) => FakeHttp.Problem(HttpStatusCode.BadRequest, null,
            new Dictionary<string, string[]> { ["Email"] = ["The Email field is not a valid e-mail address."] }));

        var ex = await Assert.ThrowsAsync<ApiException>(() => api.PostAsync<object>("auth/register", new { }));

        Assert.Equal("The Email field is not a valid e-mail address.", ex.Message);
        Assert.True(ex.Errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task Server_errors_and_html_pages_get_a_safe_message()
    {
        var api = Client((_, _) => new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>proxy</html>") });

        var ex = await Assert.ThrowsAsync<ApiException>(() => api.GetAsync<object>("events"));

        Assert.Equal(ApiException.DefaultMessage(HttpStatusCode.BadGateway), ex.Message);
        Assert.DoesNotContain("html", ex.Message);
    }

    [Fact]
    public async Task Unauthorized_without_detail_says_sign_in_again()
    {
        var api = Client((_, _) => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var ex = await Assert.ThrowsAsync<ApiException>(() => api.GetAsync<object>("bookings"));
        Assert.Equal(ApiException.SessionExpiredMessage, ex.Message);
    }

    [Fact]
    public async Task Unreachable_server_is_a_network_error()
    {
        var api = Client((_, _) => throw new HttpRequestException("No such host"));
        var ex = await Assert.ThrowsAsync<ApiException>(() => api.GetAsync<object>("events"));
        Assert.True(ex.IsNetworkError);
        Assert.Equal(ApiException.NetworkMessage, ex.Message);
    }

    [Fact]
    public async Task Enums_travel_as_strings_and_dates_as_utc_query_values()
    {
        var fake = new FakeHttp((_, _) => FakeHttp.Json(HttpStatusCode.OK, new PagedResult<EventSummary>([], 1, 20, 0, 0, false)));
        var service = new EventBooking.Mobile.Services.EventService(new ApiClient(new HttpClient(fake) { BaseAddress = new Uri("http://api.test/api/v1/") }));
        await service.GetEventsAsync(new EventQuery { Keyword = " jazz night ", SortBy = EventSortBy.Popularity, From = new DateTime(2027, 1, 2, 3, 4, 5, DateTimeKind.Utc) });

        var path = fake.Requests.Single().Path;
        Assert.Contains("keyword=jazz%20night", path);
        Assert.Contains("sortBy=Popularity", path);
        Assert.Contains("from=2027-01-02T03%3A04%3A05Z", path);
        Assert.DoesNotContain("categoryId", path);
    }
}

public class TokenRefreshTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly UserInfo User = new(5, "Priya", "priya@example.com", null, UserRole.User);

    private readonly FixedTime _time = new(Now);

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
    private readonly InMemoryTokenStore _store = new();

    private static AuthResponse Tokens(string access, string refresh, DateTime accessExpires) =>
        new(access, accessExpires, refresh, Now.UtcDateTime.AddDays(7), User);

    private Task SignInAsync(string access = "access-1", string refresh = "refresh-1", int accessMinutes = 15) =>
        _store.SaveAsync(StoredSession.From(Tokens(access, refresh, Now.UtcDateTime.AddMinutes(accessMinutes))));

    private (TokenRefresher Refresher, FakeHttp Auth) Refresher(Func<HttpRequestMessage, string?, HttpResponseMessage> respond)
    {
        var fake = new FakeHttp(respond);
        return (new TokenRefresher(_store, new HttpClient(fake) { BaseAddress = new Uri("http://api.test/api/v1/") }, _time), fake);
    }

    private static HttpClient ApiWith(ITokenRefresher refresher, FakeHttp api) =>
        new(new AuthHeaderHandler(refresher) { InnerHandler = api }) { BaseAddress = new Uri("http://api.test/api/v1/") };

    [Fact]
    public async Task Attaches_the_access_token()
    {
        await SignInAsync();
        var (refresher, _) = Refresher((_, _) => throw new InvalidOperationException("no refresh expected"));
        var api = new FakeHttp((_, _) => new HttpResponseMessage(HttpStatusCode.OK));

        await ApiWith(refresher, api).GetAsync("bookings");

        Assert.Equal("access-1", api.Requests.Single().Auth);
    }

    [Fact]
    public async Task Signed_out_requests_have_no_token()
    {
        var (refresher, _) = Refresher((_, _) => throw new InvalidOperationException());
        var api = new FakeHttp((_, _) => new HttpResponseMessage(HttpStatusCode.OK));

        await ApiWith(refresher, api).GetAsync("events");

        Assert.Null(api.Requests.Single().Auth);
    }

    [Fact]
    public async Task On_401_refreshes_once_and_repeats_the_request_with_its_body()
    {
        await SignInAsync();
        var (refresher, auth) = Refresher((_, _) =>
            FakeHttp.Json(HttpStatusCode.OK, Tokens("access-2", "refresh-2", Now.UtcDateTime.AddMinutes(15))));
        var api = new FakeHttp((req, _) => req.Headers.Authorization!.Parameter == "access-1"
            ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
            : new HttpResponseMessage(HttpStatusCode.Created));

        var response = await ApiWith(refresher, api).PostAsJsonAsync("bookings", new { eventId = 7, seatCount = 2 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(["access-1", "access-2"], api.Requests.Select(r => r.Auth));
        Assert.Equal(api.Requests[0].Body, api.Requests[1].Body);
        Assert.Contains("refresh-1", auth.Requests.Single().Body);
        Assert.Equal("refresh-2", _store.Current!.RefreshToken);
    }

    [Fact]
    public async Task Refreshes_before_sending_when_the_token_is_about_to_expire()
    {
        await SignInAsync(accessMinutes: 0);
        var (refresher, auth) = Refresher((_, _) =>
            FakeHttp.Json(HttpStatusCode.OK, Tokens("access-2", "refresh-2", Now.UtcDateTime.AddMinutes(15))));
        var api = new FakeHttp((_, _) => new HttpResponseMessage(HttpStatusCode.OK));

        await ApiWith(refresher, api).GetAsync("bookings");

        Assert.Single(auth.Requests);
        Assert.Equal("access-2", api.Requests.Single().Auth);
    }

    [Fact]
    public async Task Parallel_401s_share_one_refresh()
    {
        await SignInAsync();
        var (refresher, auth) = Refresher((_, _) =>
            FakeHttp.Json(HttpStatusCode.OK, Tokens("access-2", "refresh-2", Now.UtcDateTime.AddMinutes(15))));
        var api = new FakeHttp((req, _) => req.Headers.Authorization!.Parameter == "access-1"
            ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
            : new HttpResponseMessage(HttpStatusCode.OK));
        var client = ApiWith(refresher, api);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.GetAsync("bookings")));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Single(auth.Requests); // the rotated refresh token is never sent twice
    }

    [Fact]
    public async Task Rejected_refresh_token_ends_the_session()
    {
        await SignInAsync();
        var (refresher, _) = Refresher((_, _) => FakeHttp.Problem(HttpStatusCode.Unauthorized, "The refresh token is invalid."));
        var expired = 0;
        refresher.SessionExpired += (_, _) => expired++;
        var api = new FakeHttp((_, _) => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var response = await ApiWith(refresher, api).GetAsync("bookings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(_store.Current);
        Assert.Equal(1, expired);
    }

    [Fact]
    public async Task Expired_refresh_token_ends_the_session_without_calling_the_server()
    {
        await _store.SaveAsync(new StoredSession("a", Now.UtcDateTime.AddMinutes(-1), "r", Now.UtcDateTime.AddSeconds(-1), User));
        var (refresher, auth) = Refresher((_, _) => throw new InvalidOperationException());

        Assert.Null(await refresher.GetValidAccessTokenAsync());
        Assert.Empty(auth.Requests);
        Assert.Null(_store.Current);
    }

    [Fact]
    public async Task Offline_refresh_keeps_the_session()
    {
        await SignInAsync(accessMinutes: 0);
        var (refresher, _) = Refresher((_, _) => throw new HttpRequestException("offline"));

        var ex = await Assert.ThrowsAsync<ApiException>(() => refresher.GetValidAccessTokenAsync());

        Assert.True(ex.IsNetworkError);
        Assert.NotNull(_store.Current);
    }

    private sealed class MovableTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task While_offline_parallel_requests_fail_together_after_one_connection_attempt()
    {
        await SignInAsync(accessMinutes: 0);
        var time = new MovableTime(Now);
        var auth = new FakeHttp((_, _) => throw new HttpRequestException("offline"));
        var refresher = new TokenRefresher(_store, new HttpClient(auth) { BaseAddress = new Uri("http://api.test/api/v1/") }, time);

        var attempts = Enumerable.Range(0, 5).Select(_ => Assert.ThrowsAsync<ApiException>(() => refresher.GetValidAccessTokenAsync()));
        var errors = await Task.WhenAll(attempts);

        Assert.All(errors, e => Assert.Equal(ApiException.NetworkMessage, e.Message));
        Assert.Single(auth.Requests);

        // After the back-off the network is tried again.
        time.Now = Now + TokenRefresher.OfflineBackoff;
        await Assert.ThrowsAsync<ApiException>(() => refresher.GetValidAccessTokenAsync());
        Assert.Equal(2, auth.Requests.Count);
        Assert.NotNull(_store.Current);
    }

    [Fact]
    public async Task A_refresh_timeout_is_reported_not_swallowed()
    {
        await SignInAsync(accessMinutes: 0);
        var (refresher, _) = Refresher((_, _) => throw new TaskCanceledException("timeout"));

        var ex = await Assert.ThrowsAsync<ApiException>(() => refresher.GetValidAccessTokenAsync());

        Assert.Equal(ApiException.TimeoutMessage, ex.Message);
        Assert.NotNull(_store.Current);
    }
}

public class MobileAuthServiceTests
{
    private static readonly UserInfo User = new(5, "Priya", "priya@example.com", null, UserRole.User);
    private readonly InMemoryTokenStore _store = new();

    private static AuthResponse Tokens(UserInfo? user = null, int refreshDays = 7) =>
        new("access", DateTime.UtcNow.AddMinutes(15), "refresh", DateTime.UtcNow.AddDays(refreshDays), user ?? User);

    private AuthService Create(Func<HttpRequestMessage, string?, HttpResponseMessage> respond, out FakeHttp fake)
    {
        fake = new FakeHttp(respond);
        var api = new ApiClient(new HttpClient(fake) { BaseAddress = new Uri("http://api.test/api/v1/") });
        return new AuthService(api, _store, NSubstitute.Substitute.For<ITokenRefresher>());
    }

    [Fact]
    public async Task Login_saves_the_session()
    {
        var auth = Create((_, _) => FakeHttp.Json(HttpStatusCode.OK, Tokens()), out _);
        var changed = 0;
        auth.SessionChanged += (_, _) => changed++;

        var user = await auth.LoginAsync(new LoginRequest("priya@example.com", "Passw0rd!"));

        Assert.Equal(User, user);
        Assert.True(auth.IsSignedIn);
        Assert.Equal("refresh", _store.Current!.RefreshToken);
        Assert.Equal(1, changed);
    }

    [Fact]
    public async Task Logout_forgets_the_session_even_when_the_server_is_unreachable()
    {
        await _store.SaveAsync(StoredSession.From(Tokens()));
        var auth = Create((_, _) => throw new HttpRequestException("offline"), out var fake);

        await auth.LogoutAsync();

        Assert.False(auth.IsSignedIn);
        Assert.Contains("refresh", fake.Requests.Single().Body); // it did try to revoke the token
    }

    [Fact]
    public async Task Restore_with_an_expired_refresh_token_signs_out()
    {
        await _store.SaveAsync(StoredSession.From(Tokens(refreshDays: -1)));
        var auth = Create((_, _) => throw new InvalidOperationException("no call expected"), out _);

        Assert.False(await auth.RestoreSessionAsync());
        Assert.Null(_store.Current);
    }

    [Fact]
    public async Task Restore_offline_keeps_the_saved_session()
    {
        await _store.SaveAsync(StoredSession.From(Tokens()));
        var auth = Create((_, _) => throw new HttpRequestException("offline"), out _);

        Assert.True(await auth.RestoreSessionAsync());
    }

    [Fact]
    public async Task Restore_picks_up_a_role_changed_by_an_admin()
    {
        await _store.SaveAsync(StoredSession.From(Tokens()));
        var promoted = User with { Role = UserRole.Organizer };
        var auth = Create((_, _) => FakeHttp.Json(HttpStatusCode.OK, promoted), out _);

        Assert.True(await auth.RestoreSessionAsync());
        Assert.Equal(UserRole.Organizer, auth.CurrentUser!.Role);
    }

    [Fact]
    public async Task Restore_with_a_deactivated_account_signs_out()
    {
        await _store.SaveAsync(StoredSession.From(Tokens()));
        var auth = Create((_, _) => FakeHttp.Problem(HttpStatusCode.Forbidden, "This account has been deactivated."), out _);

        Assert.False(await auth.RestoreSessionAsync());
    }

    [Fact]
    public async Task Change_password_stores_the_new_tokens()
    {
        await _store.SaveAsync(StoredSession.From(Tokens()));
        var auth = Create((_, _) => FakeHttp.Json(HttpStatusCode.OK, Tokens() with { RefreshToken = "refresh-new" }), out var fake);

        await auth.ChangePasswordAsync(new ChangePasswordRequest("old-pass", "new-password"));

        Assert.Equal("refresh-new", _store.Current!.RefreshToken);
        Assert.Contains("currentPassword", fake.Requests.Single().Body);
    }
}
