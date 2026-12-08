using EventBooking.Models.Entities;

namespace EventBooking.Data.Repositories;

/// <summary>Categories and locations (predefined cities and venues).</summary>
public interface ILookupRepository
{
    Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Location>> GetActiveLocationsAsync(CancellationToken ct = default);
    Task<bool> IsActiveCategoryAsync(int categoryId, CancellationToken ct = default);
    Task<bool> IsActiveLocationAsync(int locationId, CancellationToken ct = default);
}
