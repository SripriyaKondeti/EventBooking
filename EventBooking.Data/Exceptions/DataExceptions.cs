namespace EventBooking.Data.Exceptions;

/// <summary>
/// The row was changed by someone else since it was loaded (rowversion mismatch).
/// The Business layer turns this into a 409 Conflict.
/// </summary>
public sealed class ConcurrencyConflictException(Exception inner)
    : Exception("The data was changed by someone else.", inner);

/// <summary>
/// A unique index or key rejected the insert/update. <see cref="IndexName"/> names the index
/// (for example UX_Bookings_User_Event_Active) so the Business layer can explain what clashed.
/// </summary>
public sealed class DuplicateKeyException(string? indexName, Exception inner)
    : Exception($"Duplicate value for unique index '{indexName}'.", inner)
{
    public string? IndexName { get; } = indexName;
}
