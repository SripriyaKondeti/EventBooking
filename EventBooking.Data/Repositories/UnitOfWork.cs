using System.Text.RegularExpressions;
using EventBooking.Data.Context;
using EventBooking.Data.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public sealed partial class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    // SQL Server error numbers for "duplicate key" (unique index / unique constraint).
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException
                                           {
                                               Number: UniqueIndexViolation or UniqueConstraintViolation
                                           } sql)
        {
            throw new DuplicateKeyException(ExtractIndexName(sql.Message), ex);
        }
    }

    public async Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct = default)
    {
        if (context.Database.CurrentTransaction is not null)
        {
            return await operation(ct);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            // Drop the entities that were added or changed in the failed attempt,
            // so a later SaveChanges on this context doesn't try to write them again.
            context.ChangeTracker.Clear();
            throw;
        }
    }

    private static string? ExtractIndexName(string message)
    {
        // 2601: "... with unique index 'UX_Bookings_Reference'. ..."
        // 2627: "Violation of UNIQUE KEY constraint 'UQ_X'. ..."
        var match = IndexNameRegex().Match(message);
        return match.Success ? match.Groups["name"].Value : null;
    }

    [GeneratedRegex(@"(?:unique index|constraint) '(?<name>[^']+)'", RegexOptions.IgnoreCase)]
    private static partial Regex IndexNameRegex();
}
