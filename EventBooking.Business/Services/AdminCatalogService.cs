using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Interfaces;
using EventBooking.Business.Mapping;
using EventBooking.Data.Exceptions;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;

namespace EventBooking.Business.Services;

/// <summary>
/// Admin maintenance of the predefined categories and venues, every event's record (list, featured flag)
/// and the system-wide dashboard. Categories and venues are deactivated, never deleted, because
/// existing events still point at them.
/// </summary>
public sealed class AdminCatalogService(
    IAdminCatalogRepository catalog,
    IEventRepository events,
    IBookingRepository bookings,
    IUnitOfWork unitOfWork,
    TimeProvider time) : IAdminCatalogService
{
    private const string CategoryNameIndex = "UX_Categories_Name";
    private const string LocationIndex = "UX_Locations_City_Venue";

    // ---------- Categories ----------

    public async Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(Actor actor, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        return (await catalog.GetCategoriesAsync(ct)).Select(c => ToDto(c.Item, c.EventCount)).ToList();
    }

    public async Task<AdminCategoryDto> CreateCategoryAsync(Actor actor, SaveCategoryRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var category = new Category();
        Apply(request, category);
        catalog.Add(category);

        await SaveCategoryAsync(category, ct);
        return ToDto(category, 0);
    }

    public async Task<AdminCategoryDto> UpdateCategoryAsync(
        int categoryId, Actor actor, SaveCategoryRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var category = await catalog.GetCategoryForUpdateAsync(categoryId, ct)
                       ?? throw new NotFoundException("Category not found.");
        Apply(request, category);

        await SaveCategoryAsync(category, ct);
        return ToDto(category, await catalog.CountEventsForCategoryAsync(categoryId, ct));
    }

    public async Task<AdminCategoryDto> SetCategoryActiveAsync(
        int categoryId, Actor actor, SetActiveRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var isActive = request.IsActive ?? throw new BusinessRuleException("IsActive is required.");
        var category = await catalog.GetCategoryForUpdateAsync(categoryId, ct)
                       ?? throw new NotFoundException("Category not found.");

        category.IsActive = isActive;
        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(category, await catalog.CountEventsForCategoryAsync(categoryId, ct));
    }

    // ---------- Locations ----------

    public async Task<IReadOnlyList<AdminLocationDto>> GetLocationsAsync(Actor actor, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        return (await catalog.GetLocationsAsync(ct)).Select(l => ToDto(l.Item, l.EventCount)).ToList();
    }

    public async Task<AdminLocationDto> CreateLocationAsync(Actor actor, SaveLocationRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var location = new Location();
        Apply(request, location);
        catalog.Add(location);

        await SaveLocationAsync(location, ct);
        return ToDto(location, 0);
    }

    public async Task<AdminLocationDto> UpdateLocationAsync(
        int locationId, Actor actor, SaveLocationRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var location = await catalog.GetLocationForUpdateAsync(locationId, ct)
                       ?? throw new NotFoundException("Location not found.");
        Apply(request, location);

        await SaveLocationAsync(location, ct);
        return ToDto(location, await catalog.CountEventsForLocationAsync(locationId, ct));
    }

    public async Task<AdminLocationDto> SetLocationActiveAsync(
        int locationId, Actor actor, SetActiveRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var isActive = request.IsActive ?? throw new BusinessRuleException("IsActive is required.");
        var location = await catalog.GetLocationForUpdateAsync(locationId, ct)
                       ?? throw new NotFoundException("Location not found.");

        location.IsActive = isActive;
        await unitOfWork.SaveChangesAsync(ct);
        return ToDto(location, await catalog.CountEventsForLocationAsync(locationId, ct));
    }

    // ---------- Events ----------

    public async Task<PagedResult<EventSummaryDto>> GetEventsAsync(
        Actor actor, AdminEventQueryParameters query, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var now = Now();

        var (items, total) = await events.SearchAllAsync(
            query.Keyword, query.Status, query.LocationId, query.StartDateFrom, query.StartDateTo,
            query.MinSeats, query.MaxSeats, (page - 1) * pageSize, pageSize, query.SortBy, query.Descending, ct);

        return new PagedResult<EventSummaryDto>(items.Select(e => e.ToSummaryDto(now)).ToList(), page, pageSize, total);
    }

    public async Task<EventDetailsDto> SetFeaturedAsync(
        int eventId, Actor actor, SetFeaturedRequest request, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var isFeatured = request.IsFeatured ?? throw new BusinessRuleException("IsFeatured is required.");
        var now = Now();

        var ev = await events.GetForUpdateAsync(eventId, ct) ?? throw new NotFoundException("Event not found.");

        if (isFeatured && ev.Status != EventStatus.Published)
            throw new ConflictException("Only published events can be featured.");
        if (isFeatured && ev.IsCompleted(now))
            throw new ConflictException("This event has already ended, so it can't be featured.");

        if (ev.IsFeatured != isFeatured)
        {
            ev.IsFeatured = isFeatured;
            try
            {
                await unitOfWork.SaveChangesAsync(ct);
            }
            catch (ConcurrencyConflictException)
            {
                throw new ConflictException("This event was changed by someone else. Refresh and try again.");
            }
        }

        var saved = await events.GetDetailsAsync(eventId, ct) ?? throw new NotFoundException("Event not found.");
        return saved.ToDetailsDto(now);
    }

    // ---------- Dashboard ----------

    public async Task<AdminDashboardDto> GetDashboardAsync(Actor actor, CancellationToken ct = default)
    {
        EnsureAdmin(actor);
        var totals = await catalog.GetSystemTotalsAsync(Now(), ct);
        var categories = await bookings.GetCategoryStatsAsync(organizerId: null, ct);

        return new AdminDashboardDto(
            totals.TotalUsers, totals.ActiveUsers, totals.Organizers,
            totals.TotalEvents, totals.PublishedEvents, totals.DraftEvents, totals.CancelledEvents, totals.UpcomingEvents,
            totals.TotalBookings, totals.TotalSeatsBooked, totals.TotalRevenue,
            categories.Select(c => c.ToDto()).ToList());
    }

    // ---------- helpers ----------

    private async Task SaveCategoryAsync(Category category, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateKeyException ex) when (ex.IndexName == CategoryNameIndex)
        {
            throw new ConflictException($"A category named \"{category.Name}\" already exists.");
        }
    }

    private async Task SaveLocationAsync(Location location, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DuplicateKeyException ex) when (ex.IndexName == LocationIndex)
        {
            throw new ConflictException($"\"{location.VenueName}\" already exists in {location.City}.");
        }
    }

    private static void Apply(SaveCategoryRequest request, Category category)
    {
        category.Name = request.Name.Trim();
        category.Description = Blank(request.Description);
        category.IconName = Blank(request.IconName);
    }

    private static void Apply(SaveLocationRequest request, Location location)
    {
        location.City = request.City.Trim();
        location.VenueName = request.VenueName.Trim();
        location.Address = request.Address.Trim();
        location.State = Blank(request.State);
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static AdminCategoryDto ToDto(Category c, int eventCount) =>
        new(c.CategoryId, c.Name, c.Description, c.IconName, c.IsActive, eventCount);

    private static AdminLocationDto ToDto(Location l, int eventCount) =>
        new(l.LocationId, l.City, l.VenueName, l.Address, l.State, l.IsActive, eventCount);

    /// The controller already requires the Admin role; this keeps the service safe on its own.
    private static void EnsureAdmin(Actor actor)
    {
        if (!actor.IsAdmin)
            throw new ForbiddenException("Only administrators can do this.");
    }

    private DateTime Now() => time.GetUtcNow().UtcDateTime;
}
