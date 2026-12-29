using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

/// <summary>A category or location with the number of events that use it.</summary>
public sealed record WithEventCount<T>(T Item, int EventCount);

/// <summary>System-wide numbers for the admin dashboard. Bookings, seats and revenue are confirmed bookings only.</summary>
public sealed record SystemTotals(
    int TotalUsers,
    int ActiveUsers,
    int Organizers,
    int TotalEvents,
    int PublishedEvents,
    int DraftEvents,
    int CancelledEvents,
    int UpcomingEvents,
    int TotalBookings,
    int TotalSeatsBooked,
    decimal TotalRevenue);

/// <summary>Admin maintenance of categories and locations, and system-wide totals.</summary>
public interface IAdminCatalogRepository
{
    /// <summary>All categories (inactive too) by name, with event counts. Read-only.</summary>
    Task<IReadOnlyList<WithEventCount<Category>>> GetCategoriesAsync(CancellationToken ct = default);

    /// <summary>Tracked, so changes are saved. Null if it doesn't exist.</summary>
    Task<Category?> GetCategoryForUpdateAsync(int categoryId, CancellationToken ct = default);

    /// <summary>All locations (inactive too) by city and venue, with event counts. Read-only.</summary>
    Task<IReadOnlyList<WithEventCount<Location>>> GetLocationsAsync(CancellationToken ct = default);

    /// <summary>Tracked, so changes are saved. Null if it doesn't exist.</summary>
    Task<Location?> GetLocationForUpdateAsync(int locationId, CancellationToken ct = default);

    Task<int> CountEventsForCategoryAsync(int categoryId, CancellationToken ct = default);
    Task<int> CountEventsForLocationAsync(int locationId, CancellationToken ct = default);

    void Add(Category category);
    void Add(Location location);

    Task<SystemTotals> GetSystemTotalsAsync(DateTime utcNow, CancellationToken ct = default);
}

public sealed class AdminCatalogRepository(AppDbContext context) : IAdminCatalogRepository
{
    public async Task<IReadOnlyList<WithEventCount<Category>>> GetCategoriesAsync(CancellationToken ct = default) =>
        await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new WithEventCount<Category>(c, c.Events.Count))
            .ToListAsync(ct);

    public Task<Category?> GetCategoryForUpdateAsync(int categoryId, CancellationToken ct = default) =>
        context.Categories.SingleOrDefaultAsync(c => c.CategoryId == categoryId, ct);

    public async Task<IReadOnlyList<WithEventCount<Location>>> GetLocationsAsync(CancellationToken ct = default) =>
        await context.Locations
            .AsNoTracking()
            .OrderBy(l => l.City)
            .ThenBy(l => l.VenueName)
            .Select(l => new WithEventCount<Location>(l, l.Events.Count))
            .ToListAsync(ct);

    public Task<Location?> GetLocationForUpdateAsync(int locationId, CancellationToken ct = default) =>
        context.Locations.SingleOrDefaultAsync(l => l.LocationId == locationId, ct);

    public Task<int> CountEventsForCategoryAsync(int categoryId, CancellationToken ct = default) =>
        context.Events.CountAsync(e => e.CategoryId == categoryId, ct);

    public Task<int> CountEventsForLocationAsync(int locationId, CancellationToken ct = default) =>
        context.Events.CountAsync(e => e.LocationId == locationId, ct);

    public void Add(Category category) => context.Categories.Add(category);

    public void Add(Location location) => context.Locations.Add(location);

    public async Task<SystemTotals> GetSystemTotalsAsync(DateTime utcNow, CancellationToken ct = default)
    {
        // One aggregate query per table. A DbContext can't run queries in parallel, so they run in turn.
        var users = await context.Users
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Active = g.Count(u => u.IsActive),
                Organizers = g.Count(u => u.RoleId == (int)UserRole.Organizer),
            })
            .FirstOrDefaultAsync(ct);

        var events = await context.Events
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Published = g.Count(e => e.Status == EventStatus.Published),
                // Keep the dashboard breakdown exhaustive if a database contains a legacy
                // status value: every non-published, non-cancelled event is still a draft.
                Drafts = g.Count(e => e.Status != EventStatus.Published && e.Status != EventStatus.Cancelled),
                Cancelled = g.Count(e => e.Status == EventStatus.Cancelled),
                Upcoming = g.Count(e => e.Status == EventStatus.Published && e.StartDateTime > utcNow),
            })
            .FirstOrDefaultAsync(ct);

        var bookings = await context.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Seats = g.Sum(b => b.BookingDetail.SeatCount),
                Revenue = g.Sum(b => b.BookingDetail.TotalAmount),
            })
            .FirstOrDefaultAsync(ct);

        // An empty table gives no group (null).
        return new SystemTotals(
            users?.Total ?? 0, users?.Active ?? 0, users?.Organizers ?? 0,
            events?.Total ?? 0, events?.Published ?? 0, events?.Drafts ?? 0, events?.Cancelled ?? 0, events?.Upcoming ?? 0,
            bookings?.Count ?? 0, bookings?.Seats ?? 0, bookings?.Revenue ?? 0m);
    }
}
