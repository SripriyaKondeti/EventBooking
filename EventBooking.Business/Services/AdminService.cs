using EventBooking.Business.Auth;
using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace EventBooking.Business.Services;

public sealed class AdminService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IUnitOfWork unitOfWork,
    IPasswordHasher<User> passwordHasher,
    TimeProvider time) : IAdminService
{
    public const int MinAdminPasswordLength = 12;

    public async Task<IReadOnlyList<AdminUserDto>> GetUsersAsync(Actor actor, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var list = await users.GetAllAsync(ct);
        return list.Select(ToDto).ToList();
    }

    public async Task<AdminUserDto> ChangeRoleAsync(
        int userId, Actor actor, ChangeUserRoleRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        if (request.Role is not { } role || !Enum.IsDefined(role))
            throw new BusinessRuleException("Choose a valid role: Admin, Organizer or User.");
        if (userId == actor.UserId)
            throw new BusinessRuleException("You can't change your own role.");

        var user = await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("User not found.");
        if (user.RoleId == (int)role)
            return ToDto(user);

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            user.RoleId = (int)role;
            await unitOfWork.SaveChangesAsync(token);

            // The role is inside the user's tokens. Revoking the refresh tokens makes them log in
            // again (and get the new role) once the current access token expires.
            await refreshTokens.RevokeAllForUserAsync(user.UserId, Now(), token);
            return ToDto(user);
        }, ct);
    }

    public async Task<AdminUserDto> SetStatusAsync(
        int userId, Actor actor, SetUserStatusRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        if (request.IsActive is not { } isActive)
            throw new BusinessRuleException("IsActive is required.");
        if (userId == actor.UserId)
            throw new BusinessRuleException("You can't change the status of your own account.");

        var user = await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("User not found.");
        if (user.IsActive == isActive)
            return ToDto(user);

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            user.IsActive = isActive;
            await unitOfWork.SaveChangesAsync(token);

            if (!isActive)
                await refreshTokens.RevokeAllForUserAsync(user.UserId, Now(), token);
            return ToDto(user);
        }, ct);
    }

    public async Task<bool> EnsureAdminAccountAsync(AdminAccountOptions options, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
            return false;
        if (options.Password.Length < MinAdminPasswordLength)
            throw new InvalidOperationException(
                $"AdminAccount:Password must be at least {MinAdminPasswordLength} characters.");

        if (await users.AnyWithRoleAsync(UserRole.Admin, ct))
            return false;

        var email = AuthService.NormalizeEmail(options.Email);
        if (await users.EmailExistsAsync(email, ct))
            throw new InvalidOperationException(
                $"Can't create the admin account: '{email}' is already registered as a non-admin user.");

        var admin = new User
        {
            FullName = options.FullName.Trim(),
            Email = email,
            RoleId = (int)UserRole.Admin,
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, options.Password);

        users.Add(admin);
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }

    /// The controller already requires the Admin role; this keeps the service safe on its own.
    private static void EnsureAdmin(Actor actor)
    {
        if (!actor.IsAdmin)
            throw new ForbiddenException("Only administrators can manage users.");
    }

    private static AdminUserDto ToDto(User u) =>
        new(u.UserId, u.FullName, u.Email, u.PhoneNumber, (UserRole)u.RoleId, u.IsActive, u.CreatedAt, u.LastLoginAt);

    private DateTime Now() => time.GetUtcNow().UtcDateTime;
}
