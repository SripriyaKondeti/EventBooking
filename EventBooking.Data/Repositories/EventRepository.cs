using EventBooking.Data.Context;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public sealed class EventRepository(AppDbContext context) : IEventRepository
{
    public async Task<(IReadOnlyList<Event> Items, int TotalCount)> SearchAsync(
        EventQueryParameters query, DateTime utcNow, CancellationToken ct = default)
    {
        var events = context.Events
            .AsNoTracking()
            .Where(e => e.Status == EventStatus.Published && e.EndDateTime > utcNow);

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            events = events.Where(e => e.Title.Contains(keyword));
        }

        if (query.CategoryId is int categoryId)
            events = events.Where(e => e.CategoryId == categoryId);

        if (query.LocationId is int locationId)
            events = events.Where(e => e.LocationId == locationId);

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim();
            events = events.Where(e => e.Location.City == city);
        }

        if (query.From is DateTime from)
            events = events.Where(e => e.StartDateTime >= from);

        if (query.To is DateTime to)
            events = events.Where(e => e.StartDateTime <= to);

        if (query.IsFeatured is bool featured)
            events = events.Where(e => e.IsFeatured == featured);

        if (query.FreeOnly)
            events = events.Where(e => e.Fee == 0);

        var totalCount = await events.CountAsync(ct);

        var items = await Sort(events, query.SortBy, query.Descending)
            .Include(e => e.Category)
            .Include(e => e.Location)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<Event> Items, int TotalCount)> SearchAllAsync(
        string? keyword, EventStatus? status, int? locationId, DateTime? startDateFrom, DateTime? startDateTo,
        int? minSeats, int? maxSeats, int skip, int take, CancellationToken ct = default)
    {
        var events = context.Events.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmed = keyword.Trim();
            events = events.Where(e => e.Title.Contains(trimmed));
        }

        if (status is EventStatus s)
            events = events.Where(e => e.Status == s);

        if (locationId is int venueId)
            events = events.Where(e => e.LocationId == venueId);
        if (startDateFrom is DateTime from)
            events = events.Where(e => e.StartDateTime >= from.Date);
        if (startDateTo is DateTime to)
            events = events.Where(e => e.StartDateTime < to.Date.AddDays(1));
        if (minSeats is int minimum)
            events = events.Where(e => e.Capacity >= minimum);
        if (maxSeats is int maximum)
            events = events.Where(e => e.Capacity <= maximum);

        var totalCount = await events.CountAsync(ct);
        var items = await events
            .Include(e => e.Category)
            .Include(e => e.Location)
            .OrderByDescending(e => e.StartDateTime)
            .ThenByDescending(e => e.EventId)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public Task<Event?> GetDetailsAsync(int eventId, CancellationToken ct = default) =>
        context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Location)
            .Include(e => e.Organizer)
            .FirstOrDefaultAsync(e => e.EventId == eventId, ct);

    public Task<Event?> GetForUpdateAsync(int eventId, CancellationToken ct = default) =>
        context.Events
            .Include(e => e.Category)
            .Include(e => e.Location)
            .FirstOrDefaultAsync(e => e.EventId == eventId, ct);

    public async Task<IReadOnlyList<Event>> GetByOrganizerAsync(int organizerId, CancellationToken ct = default) =>
        await context.Events
            .AsNoTracking()
            .Include(e => e.Category)
            .Include(e => e.Location)
            .Where(e => e.OrganizerId == organizerId)
            .OrderBy(e => e.StartDateTime)
            .ThenBy(e => e.EventId)
            .ToListAsync(ct);

    public void Add(Event entity) => context.Events.Add(entity);

    public void SetOriginalRowVersion(Event entity, byte[] rowVersion) =>
        context.Entry(entity).Property(e => e.RowVersion).OriginalValue = rowVersion;

    public async Task<bool> TryReserveSeatsAsync(int eventId, int seats, DateTime utcNow, CancellationToken ct = default)
    {
        // UPDATE Events SET BookedSeats = BookedSeats + @seats ...
        // WHERE EventId = @id AND Status = Published AND StartDateTime > @now AND BookedSeats + @seats <= Capacity
        // SQL Server locks the row for the UPDATE, so two requests can't both take the last seats.
        var rows = await context.Events
            .Where(e => e.EventId == eventId
                        && e.Status == EventStatus.Published
                        && e.StartDateTime > utcNow
                        && e.BookedSeats + seats <= e.Capacity)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.BookedSeats, e => e.BookedSeats + seats)
                .SetProperty(e => e.UpdatedAt, utcNow), ct);

        return rows == 1;
    }

    public async Task<bool> ReleaseSeatsAsync(int eventId, int seats, DateTime utcNow, CancellationToken ct = default)
    {
        var rows = await context.Events
            .Where(e => e.EventId == eventId && e.BookedSeats >= seats)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.BookedSeats, e => e.BookedSeats - seats)
                .SetProperty(e => e.UpdatedAt, utcNow), ct);

        return rows == 1;
    }

    private static IQueryable<Event> Sort(IQueryable<Event> events, EventSortBy sortBy, bool descending)
    {
        var sorted = (sortBy, descending) switch
        {
            (EventSortBy.Popularity, false) => events.OrderBy(e => e.BookedSeats),
            (EventSortBy.Popularity, true) => events.OrderByDescending(e => e.BookedSeats),
            (EventSortBy.Fee, false) => events.OrderBy(e => e.Fee),
            (EventSortBy.Fee, true) => events.OrderByDescending(e => e.Fee),
            (_, false) => events.OrderBy(e => e.StartDateTime),
            (_, true) => events.OrderByDescending(e => e.StartDateTime),
        };

        // Tie-breakers keep paging stable: the same event never shows up on two pages.
        return sorted.ThenBy(e => e.StartDateTime).ThenBy(e => e.EventId);
    }
}
