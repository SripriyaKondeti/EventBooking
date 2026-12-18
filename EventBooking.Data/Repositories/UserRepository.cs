using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public interface IUserRepository
{
    /// <summary>Tracked, so login can update LastLoginAt. <paramref name="normalizedEmail"/> must be lower-case.</summary>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default);

    /// <summary>Tracked, for profile reads and admin changes.</summary>
    Task<User?> GetByIdAsync(int userId, CancellationToken ct = default);

    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default);
    Task<bool> AnyWithRoleAsync(UserRole role, CancellationToken ct = default);

    /// <summary>Ids of active administrators (who receive password reset requests).</summary>
    Task<IReadOnlyList<int>> GetActiveAdminIdsAsync(CancellationToken ct = default);

    /// <summary>All users, newest first (admin screen).</summary>
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);

    void Add(User user);
}

public sealed class UserRepository(AppDbContext context) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        context.Users.SingleOrDefaultAsync(u => u.Email == normalizedEmail, ct);

    public Task<User?> GetByIdAsync(int userId, CancellationToken ct = default) =>
        context.Users.SingleOrDefaultAsync(u => u.UserId == userId, ct);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default) =>
        context.Users.AnyAsync(u => u.Email == normalizedEmail, ct);

    public Task<bool> AnyWithRoleAsync(UserRole role, CancellationToken ct = default) =>
        context.Users.AnyAsync(u => u.RoleId == (int)role, ct);

    public async Task<IReadOnlyList<int>> GetActiveAdminIdsAsync(CancellationToken ct = default) =>
        await context.Users
            .Where(u => u.RoleId == (int)UserRole.Admin && u.IsActive)
            .Select(u => u.UserId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default) =>
        await context.Users
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.UserId)
            .ToListAsync(ct);

    public void Add(User user) => context.Users.Add(user);
}
