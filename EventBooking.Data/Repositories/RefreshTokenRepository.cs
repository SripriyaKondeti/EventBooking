using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public interface IRefreshTokenRepository
{
    /// <summary>The stored token with its user (read-only), or null.</summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>
    /// Revokes the token only if it is still active, in one conditional UPDATE.
    /// Returns false if it was already revoked (for example by a parallel refresh).
    /// </summary>
    Task<bool> TryRevokeAsync(int refreshTokenId, DateTime utcNow, string? replacedByTokenHash, CancellationToken ct = default);

    /// <summary>Revokes every active token of the user (logout everywhere, role change, stolen token).</summary>
    Task<int> RevokeAllForUserAsync(int userId, DateTime utcNow, CancellationToken ct = default);

    /// <summary>Queued; written by the next IUnitOfWork.SaveChangesAsync.</summary>
    void Add(RefreshToken token);
}

public sealed class RefreshTokenRepository(AppDbContext context) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default) =>
        context.RefreshTokens
            .AsNoTracking()
            .Include(t => t.User)
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task<bool> TryRevokeAsync(
        int refreshTokenId, DateTime utcNow, string? replacedByTokenHash, CancellationToken ct = default) =>
        await context.RefreshTokens
            .Where(t => t.RefreshTokenId == refreshTokenId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, utcNow)
                .SetProperty(t => t.ReplacedByTokenHash, replacedByTokenHash), ct) == 1;

    public Task<int> RevokeAllForUserAsync(int userId, DateTime utcNow, CancellationToken ct = default) =>
        context.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, utcNow), ct);

    public void Add(RefreshToken token) => context.RefreshTokens.Add(token);
}
