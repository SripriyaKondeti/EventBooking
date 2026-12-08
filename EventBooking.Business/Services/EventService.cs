using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Business.Mapping;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Enums;

namespace EventBooking.Business.Services;

public sealed class EventService(IEventRepository events, TimeProvider time) : IEventService
{
    public const int MaxPageSize = 50;

    public async Task<PagedResult<EventSummaryDto>> SearchAsync(EventQueryParameters query, CancellationToken ct = default)
    {
        if (query.From is DateTime from && query.To is DateTime to && from > to)
            throw new BusinessRuleException("'From' date must be on or before 'To' date.");

        // Never trust paging values from the query string.
        query.Page = Math.Max(1, query.Page);
        query.PageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var now = time.GetUtcNow().UtcDateTime;
        var (items, total) = await events.SearchAsync(query, now, ct);

        return new PagedResult<EventSummaryDto>(
            items.Select(e => e.ToSummaryDto(now)).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<EventDetailsDto> GetByIdAsync(int eventId, Actor? viewer, CancellationToken ct = default)
    {
        var ev = await events.GetDetailsAsync(eventId, ct);

        // Someone else's draft is reported as "not found", so drafts don't leak.
        if (ev is null || (ev.Status == EventStatus.Draft && viewer?.CanManage(ev) != true))
            throw new NotFoundException("Event not found.");

        return ev.ToDetailsDto(time.GetUtcNow().UtcDateTime);
    }
}
