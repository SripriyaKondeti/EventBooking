using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public sealed class LookupRepository(AppDbContext context) : ILookupRepository
{
    public async Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken ct = default) =>
        await context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Location>> GetActiveLocationsAsync(CancellationToken ct = default) =>
        await context.Locations
            .AsNoTracking()
            .Where(l => l.IsActive)
            .OrderBy(l => l.City)
            .ThenBy(l => l.VenueName)
            .ToListAsync(ct);

    public Task<bool> IsActiveCategoryAsync(int categoryId, CancellationToken ct = default) =>
        context.Categories.AnyAsync(c => c.CategoryId == categoryId && c.IsActive, ct);

    public Task<bool> IsActiveLocationAsync(int locationId, CancellationToken ct = default) =>
        context.Locations.AnyAsync(l => l.LocationId == locationId && l.IsActive, ct);
}
