using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public interface IPasswordResetRepository
{
    Task<bool> HasPendingAsync(int userId, CancellationToken ct = default);

    /// <summary>Tracked, with the user, so it can be completed or rejected.</summary>
    Task<PasswordResetRequest?> GetForUpdateAsync(int requestId, CancellationToken ct = default);

    /// <summary>
    /// Requests for the admin screen (no tracking), with the user and the admin who handled it:
    /// pending first, then newest first. <paramref name="status"/> null means every status.
    /// </summary>
    Task<IReadOnlyList<PasswordResetRequest>> GetListAsync(PasswordResetStatus? status, int take, CancellationToken ct = default);

    /// <summary>Queued; written by the next IUnitOfWork.SaveChangesAsync.</summary>
    void Add(PasswordResetRequest request);
}

public sealed class PasswordResetRepository(AppDbContext context) : IPasswordResetRepository
{
    public Task<bool> HasPendingAsync(int userId, CancellationToken ct = default) =>
        context.PasswordResetRequests.AnyAsync(r => r.UserId == userId && r.Status == PasswordResetStatus.Pending, ct);

    public Task<PasswordResetRequest?> GetForUpdateAsync(int requestId, CancellationToken ct = default) =>
        context.PasswordResetRequests
            .Include(r => r.User)
            .SingleOrDefaultAsync(r => r.PasswordResetRequestId == requestId, ct);

    public async Task<IReadOnlyList<PasswordResetRequest>> GetListAsync(
        PasswordResetStatus? status, int take, CancellationToken ct = default)
    {
        var query = context.PasswordResetRequests.AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.ResolvedBy)
            .AsQueryable();

        if (status is { } s)
            query = query.Where(r => r.Status == s);

        return await query
            .OrderBy(r => r.Status)                 // Pending (1) first
            .ThenByDescending(r => r.RequestedAt)
            .Take(take)
            .ToListAsync(ct);
    }

    public void Add(PasswordResetRequest request) => context.PasswordResetRequests.Add(request);
}
