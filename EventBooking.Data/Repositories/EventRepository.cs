using EventBooking.Data.Context;
using System.Text.RegularExpressions;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public sealed partial class EventRepository(AppDbContext context) : IEventRepository
{
    public async Task<(IReadOnlyList<Event> Items, int TotalCount)> SearchAsync(
        EventQueryParameters query, DateTime utcNow, CancellationToken ct = default)
    {
        var events = context.Events
            .AsNoTracking()
            .Where(e => e.Status == EventStatus.Published && e.EndDateTime > utcNow);

        events = WhereKeyword(events, query.Keyword);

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
        int? minSeats, int? maxSeats, int skip, int take,
        AdminEventSortBy sortBy = AdminEventSortBy.Date, bool descending = true, CancellationToken ct = default)
    {
        var events = context.Events.AsNoTracking();

        events = WhereKeyword(events, keyword);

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
        var items = await SortForAdmin(events, sortBy, descending)
            .Include(e => e.Category)
            .Include(e => e.Location)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    /// <summary>
    /// Global search: the keyword is split into words, and an event matches when every word appears in
    /// its title, description, category, venue, city, state, address or organizer name.
    /// </summary>
    private static IQueryable<Event> WhereKeyword(IQueryable<Event> events, string? keyword)
    {
        foreach (var term in KeywordTerms(keyword))
        {
            // Words that name a property rather than text: "free", "featured", or a status like "draft".
            var isFree = term.Equals("free", StringComparison.OrdinalIgnoreCase);
            var isFeatured = term.Equals("featured", StringComparison.OrdinalIgnoreCase);
            var isStatus = Enum.TryParse<EventStatus>(term, ignoreCase: true, out var status) && !int.TryParse(term, out _);

            // Apostrophes are ignored on both sides, so "new years" finds "New Year's".
            events = events.Where(e =>
                e.Title.Replace("'", "").Replace("\u2019", "").Contains(term) ||
                e.Description.Replace("'", "").Replace("\u2019", "").Contains(term) ||
                e.Category.Name.Replace("'", "").Contains(term) ||
                e.Location.VenueName.Replace("'", "").Contains(term) ||
                e.Location.City.Contains(term) ||
                (e.Location.State != null && e.Location.State.Contains(term)) ||
                e.Location.Address.Contains(term) ||
                e.Organizer.FullName.Replace("'", "").Contains(term) ||
                e.Fee.ToString().Contains(term) ||
                (isFree && e.Fee == 0) ||
                (isFeatured && e.IsFeatured) ||
                (isStatus && e.Status == status));
        }

        return events;
    }

    /// <summary>
    /// The words of a keyword: apostrophes dropped, thousands separators in numbers dropped ("1,499" → "1499"),
    /// then split on spaces and punctuation ("street-food" → "street", "food").
    /// </summary>
    internal static IEnumerable<string> KeywordTerms(string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            return [];

        var text = keyword.Replace("'", "").Replace("\u2019", "");
        text = DigitGroupSeparator().Replace(text, "");
        return NonWordCharacters().Split(text)
            .Where(t => t.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxKeywordTerms);
    }

    [GeneratedRegex(@"(?<=\d),(?=\d)")]
    private static partial Regex DigitGroupSeparator();

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWordCharacters();

    /// <summary>Sorting for the admin table; ties fall back to the event id so paging stays stable.</summary>
    private static IQueryable<Event> SortForAdmin(IQueryable<Event> events, AdminEventSortBy sortBy, bool descending)
    {
        var sorted = sortBy switch
        {
            AdminEventSortBy.Title => descending ? events.OrderByDescending(e => e.Title) : events.OrderBy(e => e.Title),
            AdminEventSortBy.Venue => descending
                ? events.OrderByDescending(e => e.Location.VenueName).ThenByDescending(e => e.Location.City)
                : events.OrderBy(e => e.Location.VenueName).ThenBy(e => e.Location.City),
            AdminEventSortBy.Booked => descending ? events.OrderByDescending(e => e.BookedSeats) : events.OrderBy(e => e.BookedSeats),
            AdminEventSortBy.Status => descending ? events.OrderByDescending(e => e.Status) : events.OrderBy(e => e.Status),
            _ => descending ? events.OrderByDescending(e => e.StartDateTime) : events.OrderBy(e => e.StartDateTime),
        };
        return descending ? sorted.ThenByDescending(e => e.EventId) : sorted.ThenBy(e => e.EventId);
    }

    /// <summary>Caps the words of one search so a long keyword can't build a very large query.</summary>
    private const int MaxKeywordTerms = 8;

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
