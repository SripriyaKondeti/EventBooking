namespace EventBooking.Data.Repositories;

/// <summary>
/// Saves all changes made through the repositories in one go, and runs multi-step work
/// (for example "reserve seats, then insert the booking") inside one database transaction.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves tracked changes.
    /// Throws <see cref="Exceptions.ConcurrencyConflictException"/> on a rowversion mismatch and
    /// <see cref="Exceptions.DuplicateKeyException"/> when a unique index is violated.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Runs <paramref name="operation"/> in a transaction: committed if it returns, rolled back if it throws.
    /// If a transaction is already open, the operation joins it.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct = default);
}
