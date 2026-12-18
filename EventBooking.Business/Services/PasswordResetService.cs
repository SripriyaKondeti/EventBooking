using EventBooking.Business.Auth;
using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace EventBooking.Business.Services;

/// <summary>
/// Forgot password without email: the user's request goes to the administrators, and an administrator
/// sets a temporary password that they give to the user. Logs carry ids only, never emails or passwords.
/// </summary>
public sealed class PasswordResetService(
    IUserRepository users,
    IPasswordResetRepository resets,
    IRefreshTokenRepository refreshTokens,
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    IPasswordHasher<User> passwordHasher,
    TimeProvider time,
    ILogger<PasswordResetService> logger) : IPasswordResetService
{
    private const string PendingPerUserIndex = "UX_PasswordResetRequests_User_Pending";
    private const int MaxListed = 200;

    public async Task RequestAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        // Same outcome for unknown, deactivated and already-pending accounts, so the endpoint
        // doesn't reveal which emails are registered.
        var user = await users.GetByEmailAsync(AuthService.NormalizeEmail(request.Email), ct);
        if (user is not { IsActive: true })
            return;
        if (await resets.HasPendingAsync(user.UserId, ct))
            return;

        var now = Now();
        resets.Add(new PasswordResetRequest { UserId = user.UserId, RequestedAt = now });

        var adminIds = await users.GetActiveAdminIdsAsync(ct);
        notifications.AddRange(adminIds.Select(adminId => new Notification
        {
            UserId = adminId,
            Type = NotificationType.PasswordResetRequested,
            Title = "Password reset requested",
            Message = $"{user.FullName} ({user.Email}) forgot their password. Open Admin > Password resets to set a temporary one.",
            CreatedAt = now,
        }));

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateKeyException ex) when (ex.IndexName == PendingPerUserIndex)
        {
            return; // the same request arrived twice at the same moment; one is enough
        }

        logger.LogInformation("User {UserId} requested a password reset", user.UserId);
    }

    public async Task<IReadOnlyList<PasswordResetRequestDto>> GetRequestsAsync(
        Actor actor, PasswordResetQueryParameters query, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        if (query.Status is { } status && !Enum.IsDefined(status))
            throw new BusinessRuleException("Choose a valid status: Pending, Completed or Rejected.");

        var list = await resets.GetListAsync(query.Status, MaxListed, ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<PasswordResetCompletedDto> CompleteAsync(int requestId, Actor actor, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var temporaryPassword = TemporaryPassword.Create();
        var now = Now();

        var completed = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var (request, admin) = await LoadPendingAsync(requestId, actor, token);
            if (!request.User.IsActive)
                throw new ConflictException("This account is deactivated. Activate it in Users first, or reject the request.");

            request.User.PasswordHash = passwordHasher.HashPassword(request.User, temporaryPassword);
            Resolve(request, PasswordResetStatus.Completed, admin, now);

            notifications.AddRange([new Notification
            {
                UserId = request.UserId,
                Type = NotificationType.PasswordReset,
                Title = "Password reset",
                Message = "An administrator reset your password. Change the temporary password in Profile > Change password.",
                CreatedAt = now,
            }]);

            await SaveAsync(token);

            // Every session of the user ends: devices signed in with the old password must sign in again.
            await refreshTokens.RevokeAllForUserAsync(request.UserId, now, token);
            return request;
        }, ct);

        logger.LogInformation("Admin {AdminId} reset the password of user {UserId} (request {RequestId})",
            actor.UserId, completed.UserId, completed.PasswordResetRequestId);
        return new PasswordResetCompletedDto(ToDto(completed), temporaryPassword);
    }

    public async Task<PasswordResetRequestDto> RejectAsync(int requestId, Actor actor, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var (request, admin) = await LoadPendingAsync(requestId, actor, ct);

        Resolve(request, PasswordResetStatus.Rejected, admin, Now());
        await SaveAsync(ct);

        logger.LogInformation("Admin {AdminId} rejected password reset request {RequestId}",
            actor.UserId, request.PasswordResetRequestId);
        return ToDto(request);
    }

    private async Task<(PasswordResetRequest Request, User Admin)> LoadPendingAsync(
        int requestId, Actor actor, CancellationToken ct)
    {
        var request = await resets.GetForUpdateAsync(requestId, ct)
                      ?? throw new NotFoundException("Password reset request not found.");
        if (request.Status != PasswordResetStatus.Pending)
            throw new ConflictException($"This request was already {request.Status.ToString().ToLowerInvariant()}.");
        if (request.UserId == actor.UserId)
            throw new BusinessRuleException("You can't handle your own request. Another administrator has to, or use Change password if you are signed in.");

        var admin = await users.GetByIdAsync(actor.UserId, ct) ?? throw new NotFoundException("User not found.");
        return (request, admin);
    }

    private static void Resolve(PasswordResetRequest request, PasswordResetStatus status, User admin, DateTime now)
    {
        request.Status = status;
        request.ResolvedAt = now;
        request.ResolvedByUserId = admin.UserId;
        request.ResolvedBy = admin;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            throw new ConflictException("Another administrator handled this request at the same time. Refresh the list.");
        }
    }

    /// The controller already requires the Admin role; this keeps the service safe on its own.
    private static void EnsureAdmin(Actor actor)
    {
        if (!actor.IsAdmin)
            throw new ForbiddenException("Only administrators can handle password resets.");
    }

    private static PasswordResetRequestDto ToDto(PasswordResetRequest r) => new(
        r.PasswordResetRequestId,
        r.UserId,
        r.User.FullName,
        r.User.Email,
        r.User.IsActive,
        r.Status,
        r.RequestedAt,
        r.ResolvedAt,
        r.ResolvedBy?.FullName);

    private DateTime Now() => time.GetUtcNow().UtcDateTime;
}
