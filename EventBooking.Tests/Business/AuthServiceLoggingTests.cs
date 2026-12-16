using EventBooking.Business.Auth;
using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Services;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace EventBooking.Tests.Business;

/// <summary>Sign-in events are logged by user id, without emails, passwords or tokens.</summary>
public class AuthServiceLoggingTests
{
    private const string Email = "someone@example.com";
    private const string Password = "Passw0rd!";
    private const string NewPassword = "N3w-Passw0rd!";
    private const string AccessToken = "test-access-token";

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly IAccessTokenIssuer _issuer = Substitute.For<IAccessTokenIssuer>();
    private readonly PasswordHasher<User> _hasher = new();
    private readonly ListLogger<AuthService> _log = new();
    private readonly User _user;

    public AuthServiceLoggingTests()
    {
        _issuer.Issue(Arg.Any<User>()).Returns(new IssuedAccessToken(AccessToken, Build.Now.AddMinutes(15)));
        _user = new User { UserId = Build.UserId, FullName = "Some One", Email = Email, RoleId = (int)UserRole.User, IsActive = true };
        _user.PasswordHash = _hasher.HashPassword(_user, Password);
        _users.GetByEmailAsync(Email).Returns(_user);
        _users.GetByIdAsync(Build.UserId).Returns(_user);
    }

    private AuthService CreateSut() => new(_users, _refreshTokens, new FakeUnitOfWork(), _hasher, _issuer,
        Options.Create(new AuthOptions()), new FixedTimeProvider(Build.Now), _log);

    [Fact]
    public async Task Register_is_logged()
    {
        _users.Add(Arg.Do<User>(u => u.UserId = 42)); // the database would set the id

        var auth = await CreateSut().RegisterAsync(
            new RegisterRequest { FullName = "New Person", Email = Email, Password = Password });

        AssertLogged(LogLevel.Information, "User 42 registered", auth.RefreshToken);
    }

    [Fact]
    public async Task Login_is_logged()
    {
        var auth = await CreateSut().LoginAsync(new LoginRequest { Email = Email, Password = Password });

        AssertLogged(LogLevel.Information, "User 3 logged in", auth.RefreshToken);
    }

    [Fact]
    public async Task A_failed_login_is_not_logged_as_a_login()
    {
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateSut().LoginAsync(new LoginRequest { Email = Email, Password = "wrong" }));

        Assert.Empty(_log.Entries); // ApiExceptionHandler logs the 401
    }

    [Fact]
    public async Task Password_change_is_logged()
    {
        var auth = await CreateSut().ChangePasswordAsync(new Actor(Build.UserId, UserRole.User),
            new ChangePasswordRequest { CurrentPassword = Password, NewPassword = NewPassword });

        AssertLogged(LogLevel.Information, "User 3 changed their password", auth.RefreshToken);
    }

    [Fact]
    public async Task Logout_is_logged()
    {
        var token = StoreToken(new RefreshToken { RefreshTokenId = 5, UserId = Build.UserId });
        _refreshTokens.TryRevokeAsync(5, Build.Now, null).Returns(true);

        await CreateSut().LogoutAsync(new RefreshTokenRequest { RefreshToken = token });

        AssertLogged(LogLevel.Information, "User 3 logged out", token);
    }

    [Fact]
    public async Task Reuse_of_an_exchanged_refresh_token_is_logged_as_a_warning()
    {
        var token = StoreToken(new RefreshToken
        {
            UserId = Build.UserId,
            RevokedAt = Build.Now.AddHours(-1),
            ReplacedByTokenHash = "next-token-hash",
        });

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            CreateSut().RefreshAsync(new RefreshTokenRequest { RefreshToken = token }));

        AssertLogged(LogLevel.Warning,
            "An already used refresh token was sent again for user 3; all their sessions were revoked", token);
    }

    private string StoreToken(RefreshToken stored)
    {
        var token = RefreshTokenValue.Create();
        stored.TokenHash = RefreshTokenValue.Hash(token);
        _refreshTokens.GetByHashAsync(stored.TokenHash).Returns(stored);
        return token;
    }

    /// <summary>Exactly this one line was logged, so nothing secret can have been logged next to it.</summary>
    private void AssertLogged(LogLevel level, string message, string refreshToken)
    {
        Assert.Equal((level, message), Assert.Single(_log.Entries));
        Assert.All([Email, Password, NewPassword, AccessToken, refreshToken],
            secret => Assert.DoesNotContain(secret, message));
    }
}
