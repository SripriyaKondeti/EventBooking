using EventBooking.Business.Auth;
using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventBooking.Business.Services;

// Logs carry user ids only: never emails, passwords or tokens.
public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IPasswordHasher<User> passwordHasher,
    IAccessTokenIssuer accessTokens,
    IOptions<AuthOptions> options,
    TimeProvider time,
    ILogger<AuthService> logger) : IAuthService
{
    private const string EmailIndex = "UX_Users_Email";
    private const string InvalidCredentials = "Invalid email or password.";
    private const string InvalidRefreshToken = "The refresh token is invalid or has expired. Please log in again.";

    // Used to spend the same time on unknown emails as on wrong passwords,
    // so response times don't reveal which emails are registered.
    private static readonly User DummyUser = new();
    private static readonly Lazy<string> DummyHash =
        new(() => new PasswordHasher<User>().HashPassword(DummyUser, Guid.NewGuid().ToString()));

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = NormalizeEmail(request.Email);
        var now = Now();

        if (await users.EmailExistsAsync(email, ct))
            throw new ConflictException("This email is already registered.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            RoleId = (int)UserRole.User, // self sign-up is always a plain user; admins promote organizers
            LastLoginAt = now,
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var registered = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            users.Add(user);
            try
            {
                await unitOfWork.SaveChangesAsync(token); // the user id is needed for the token
            }
            catch (DuplicateKeyException ex) when (ex.IndexName == EmailIndex)
            {
                throw new ConflictException("This email is already registered.");
            }

            var response = IssueTokens(user, now, out _);
            await unitOfWork.SaveChangesAsync(token);
            return response;
        }, ct);

        logger.LogInformation("User {UserId} registered", user.UserId);
        return registered;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(request.Email), ct);
        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(DummyUser, DummyHash.Value, request.Password);
            throw new UnauthorizedException(InvalidCredentials);
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedException(InvalidCredentials);

        // Only said after a correct password, so it doesn't reveal anything to a guesser.
        if (!user.IsActive)
            throw new ForbiddenException("This account has been deactivated. Please contact support.");

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var now = Now();
        user.LastLoginAt = now;
        var response = IssueTokens(user, now, out _);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("User {UserId} logged in", user.UserId);
        return response;
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var now = Now();
        var stored = await refreshTokens.GetByHashAsync(RefreshTokenValue.Hash(request.RefreshToken), ct)
                     ?? throw new UnauthorizedException(InvalidRefreshToken);

        if (stored.RevokedAt is not null)
        {
            // A token that was already exchanged is being used again: someone has a copy.
            // Sign the user out everywhere so the copy becomes useless.
            if (stored.ReplacedByTokenHash is not null)
            {
                await refreshTokens.RevokeAllForUserAsync(stored.UserId, now, ct);
                logger.LogWarning(
                    "An already used refresh token was sent again for user {UserId}; all their sessions were revoked",
                    stored.UserId);
            }

            throw new UnauthorizedException(InvalidRefreshToken);
        }

        if (stored.ExpiresAt <= now || !stored.User.IsActive)
            throw new UnauthorizedException(InvalidRefreshToken);

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var response = IssueTokens(stored.User, now, out var newHash);

            // Conditional UPDATE: if a parallel request already rotated this token, this one loses.
            if (!await refreshTokens.TryRevokeAsync(stored.RefreshTokenId, now, newHash, token))
                throw new UnauthorizedException(InvalidRefreshToken);

            await unitOfWork.SaveChangesAsync(token);
            return response;
        }, ct);
    }

    public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken ct = default)
    {
        var stored = await refreshTokens.GetByHashAsync(RefreshTokenValue.Hash(request.RefreshToken), ct);
        if (stored is { RevokedAt: null }
            && await refreshTokens.TryRevokeAsync(stored.RefreshTokenId, Now(), null, ct))
            logger.LogInformation("User {UserId} logged out", stored.UserId);
    }

    public async Task<UserDto> GetProfileAsync(Actor actor, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(actor.UserId, ct)
                   ?? throw new NotFoundException("User not found.");
        return ToUserDto(user);
    }

    public async Task<UserDto> UpdateProfileAsync(Actor actor, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(actor.UserId, ct)
                   ?? throw new NotFoundException("User not found.");

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        await unitOfWork.SaveChangesAsync(ct);

        return ToUserDto(user);
    }

    public async Task<AuthResponse> ChangePasswordAsync(
        Actor actor, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(actor.UserId, ct)
                   ?? throw new NotFoundException("User not found.");

        if (!user.IsActive)
            throw new ForbiddenException("This account has been deactivated. Please contact support.");

        // 400, not 401: a 401 would make the app think the session expired and log the user out.
        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword)
            == PasswordVerificationResult.Failed)
            throw new BusinessRuleException("The current password is incorrect.");

        if (request.NewPassword == request.CurrentPassword)
            throw new BusinessRuleException("The new password must be different from the current one.");

        var now = Now();
        var changed = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);

            // Anyone holding an old refresh token (another phone, or a thief) is signed out.
            await refreshTokens.RevokeAllForUserAsync(user.UserId, now, token);

            var response = IssueTokens(user, now, out _);
            await unitOfWork.SaveChangesAsync(token);
            return response;
        }, ct);

        logger.LogInformation("User {UserId} changed their password", user.UserId);
        return changed;
    }

    internal static UserDto ToUserDto(User user) =>
        new(user.UserId, user.FullName, user.Email, user.PhoneNumber, (UserRole)user.RoleId);

    internal static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>Creates the access token and queues a new refresh token row (saved by the caller).</summary>
    private AuthResponse IssueTokens(User user, DateTime now, out string refreshTokenHash)
    {
        var access = accessTokens.Issue(user);

        var refreshToken = RefreshTokenValue.Create();
        refreshTokenHash = RefreshTokenValue.Hash(refreshToken);
        var refreshExpiresAt = now.AddDays(options.Value.RefreshTokenDays);

        refreshTokens.Add(new RefreshToken
        {
            UserId = user.UserId,
            TokenHash = refreshTokenHash,
            CreatedAt = now,
            ExpiresAt = refreshExpiresAt,
        });

        return new AuthResponse(access.Token, access.ExpiresAt, refreshToken, refreshExpiresAt, ToUserDto(user));
    }

    private DateTime Now() => time.GetUtcNow().UtcDateTime;
}
