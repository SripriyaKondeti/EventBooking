using EventBooking.Business.Interfaces;
using EventBooking.Business.Mapping;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Lookups;

namespace EventBooking.Business.Services;

public sealed class LookupService(ILookupRepository lookups) : ILookupService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        (await lookups.GetActiveCategoriesAsync(ct)).Select(c => c.ToDto()).ToList();

    public async Task<IReadOnlyList<LocationDto>> GetLocationsAsync(CancellationToken ct = default) =>
        (await lookups.GetActiveLocationsAsync(ct)).Select(l => l.ToDto()).ToList();
}
