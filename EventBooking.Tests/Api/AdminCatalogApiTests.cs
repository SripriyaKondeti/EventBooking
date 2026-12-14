using System.Net;
using System.Net.Http.Json;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.DTOs.Lookups;
using EventBooking.Models.DTOs.Organizer;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// Admin categories, locations, event records, featured flag and dashboards.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class AdminCatalogApiTests(ApiFactory api)
{
    private static string Unique(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..30];

    // ---------- Categories ----------

    [Fact]
    public async Task Category_create_update_list_and_duplicate()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var name = Unique("Category");

        var created = await admin.PostAsJsonAsync("/api/v1/admin/categories",
            new SaveCategoryRequest { Name = $"  {name}  ", Description = "Desc", IconName = "star" }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var category = (await created.Content.ReadFromJsonAsync<AdminCategoryDto>(Json))!;
        Assert.Equal(name, category.Name);
        Assert.True(category.IsActive);
        Assert.Equal(0, category.EventCount);

        // Duplicate name (any case) -> 409.
        var duplicate = await admin.PostAsJsonAsync("/api/v1/admin/categories", new SaveCategoryRequest { Name = name.ToUpperInvariant() }, Json);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Contains("already exists", (await duplicate.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);

        var renamed = Unique("Renamed");
        var updated = await admin.PutAsJsonAsync($"/api/v1/admin/categories/{category.CategoryId}",
            new SaveCategoryRequest { Name = renamed, Description = null }, Json);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = (await updated.Content.ReadFromJsonAsync<AdminCategoryDto>(Json))!;
        Assert.Equal(renamed, after.Name);
        Assert.Null(after.Description);

        var all = await admin.GetFromJsonAsync<List<AdminCategoryDto>>("/api/v1/admin/categories", Json);
        Assert.Contains(all!, c => c.CategoryId == category.CategoryId && c.Name == renamed);
        Assert.Contains(all!, c => c.Name == "Technology" && c.EventCount >= 0); // seeded

        // Renaming onto an existing name -> 409.
        var clash = await admin.PutAsJsonAsync($"/api/v1/admin/categories/{category.CategoryId}",
            new SaveCategoryRequest { Name = "Technology" }, Json);
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
    }

    [Fact]
    public async Task Category_validation_and_404()
    {
        var admin = api.As(await api.LoginAdminAsync());

        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/v1/admin/categories", new SaveCategoryRequest { Name = "A" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PostAsJsonAsync("/api/v1/admin/categories", new { name = "Valid", iconName = new string('x', 51) }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.PutAsJsonAsync("/api/v1/admin/categories/999999", new SaveCategoryRequest { Name = "Valid name" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.PutAsJsonAsync("/api/v1/admin/categories/999999/status", new SetActiveRequest { IsActive = false }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await admin.PutAsJsonAsync("/api/v1/admin/categories/1/status", new { }, Json)).StatusCode);
    }

    [Fact]
    public async Task Deactivated_category_is_hidden_and_rejected_for_new_events_but_existing_events_keep_it()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var organizer = await api.CreateOrganizerAsync();
        var category = await CreateCategoryAsync(admin);

        // An event created while the category is active.
        var existing = await CreateEventAsync(api.As(organizer), categoryId: category.CategoryId);

        var deactivated = await admin.PutAsJsonAsync($"/api/v1/admin/categories/{category.CategoryId}/status",
            new SetActiveRequest { IsActive = false }, Json);
        var dto = (await deactivated.Content.ReadFromJsonAsync<AdminCategoryDto>(Json))!;
        Assert.False(dto.IsActive);
        Assert.Equal(1, dto.EventCount);

        var lookups = await api.Anonymous().GetFromJsonAsync<List<CategoryDto>>("/api/v1/lookups/categories", Json);
        Assert.DoesNotContain(lookups!, c => c.CategoryId == category.CategoryId);

        var create = await api.As(organizer).PostAsJsonAsync("/api/v1/organizer/events",
            NewEvent() with { CategoryId = category.CategoryId }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal("Choose a valid category.", (await create.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);

        // The existing event can still be edited without changing its category.
        var edit = await api.As(organizer).PutAsJsonAsync($"/api/v1/organizer/events/{existing.EventId}", UpdateFrom(existing), Json);
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        // Reactivating brings it back.
        await admin.PutAsJsonAsync($"/api/v1/admin/categories/{category.CategoryId}/status", new SetActiveRequest { IsActive = true }, Json);
        lookups = await api.Anonymous().GetFromJsonAsync<List<CategoryDto>>("/api/v1/lookups/categories", Json);
        Assert.Contains(lookups!, c => c.CategoryId == category.CategoryId);
    }

    // ---------- Locations ----------

    [Fact]
    public async Task Location_create_update_deactivate_and_duplicate()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var venue = Unique("Venue");

        var created = await admin.PostAsJsonAsync("/api/v1/admin/locations",
            new SaveLocationRequest { City = "Pune", VenueName = venue, Address = "1 Main Road", State = "Maharashtra" }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = (await created.Content.ReadFromJsonAsync<AdminLocationDto>(Json))!;
        Assert.Equal(("Pune", venue, true, 0), (location.City, location.VenueName, location.IsActive, location.EventCount));

        // Same venue in the same city -> 409; same venue name in another city is fine.
        var duplicate = await admin.PostAsJsonAsync("/api/v1/admin/locations",
            new SaveLocationRequest { City = "Pune", VenueName = venue, Address = "Elsewhere" }, Json);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var otherCity = await admin.PostAsJsonAsync("/api/v1/admin/locations",
            new SaveLocationRequest { City = "Nagpur", VenueName = venue, Address = "Elsewhere" }, Json);
        Assert.Equal(HttpStatusCode.Created, otherCity.StatusCode);

        var updated = await admin.PutAsJsonAsync($"/api/v1/admin/locations/{location.LocationId}",
            new SaveLocationRequest { City = "Pune", VenueName = venue, Address = "2 New Road", State = null }, Json);
        var after = (await updated.Content.ReadFromJsonAsync<AdminLocationDto>(Json))!;
        Assert.Equal(("2 New Road", (string?)null), (after.Address, after.State));

        var publicList = await api.Anonymous().GetFromJsonAsync<List<LocationDto>>("/api/v1/lookups/locations", Json);
        Assert.Contains(publicList!, l => l.LocationId == location.LocationId);

        var off = await admin.PutAsJsonAsync($"/api/v1/admin/locations/{location.LocationId}/status", new SetActiveRequest { IsActive = false }, Json);
        Assert.False((await off.Content.ReadFromJsonAsync<AdminLocationDto>(Json))!.IsActive);

        publicList = await api.Anonymous().GetFromJsonAsync<List<LocationDto>>("/api/v1/lookups/locations", Json);
        Assert.DoesNotContain(publicList!, l => l.LocationId == location.LocationId);

        var all = await admin.GetFromJsonAsync<List<AdminLocationDto>>("/api/v1/admin/locations", Json);
        Assert.Contains(all!, l => l.LocationId == location.LocationId && !l.IsActive);

        var organizer = api.As(await api.CreateOrganizerAsync());
        var create = await organizer.PostAsJsonAsync("/api/v1/organizer/events", NewEvent() with { LocationId = location.LocationId }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal("Choose a valid venue.", (await create.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);
    }

    [Fact]
    public async Task Location_validation_and_404()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var missing = await admin.PostAsJsonAsync("/api/v1/admin/locations", new { city = "Pune" }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        var errors = (await missing.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json))!.Errors;
        Assert.Contains("VenueName", errors.Keys);
        Assert.Contains("Address", errors.Keys);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/v1/admin/locations/999999",
            new SaveLocationRequest { City = "Pune", VenueName = "Venue", Address = "Road" }, Json)).StatusCode);
    }

    // ---------- Events ----------

    [Fact]
    public async Task Admin_event_list_includes_drafts_and_cancelled_and_filters()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var organizer = await api.CreateOrganizerAsync();
        var marker = Unique("Marker");
        var draft = await CreateEventAsync(api.As(organizer), publish: false, title: $"{marker} draft");
        var published = await CreateEventAsync(api.As(organizer), title: $"{marker} live");

        var all = await admin.GetFromJsonAsync<PagedResult<EventSummaryDto>>($"/api/v1/admin/events?keyword={Uri.EscapeDataString(marker)}", Json);
        Assert.Equal(2, all!.TotalCount);
        Assert.Contains(all.Items, e => e.EventId == draft.EventId && e.Status == EventStatus.Draft);

        var drafts = await admin.GetFromJsonAsync<PagedResult<EventSummaryDto>>(
            $"/api/v1/admin/events?keyword={Uri.EscapeDataString(marker)}&status=Draft", Json);
        Assert.Equal(draft.EventId, Assert.Single(drafts!.Items).EventId);

        var page = await admin.GetFromJsonAsync<PagedResult<EventSummaryDto>>("/api/v1/admin/events?page=1&pageSize=1", Json);
        Assert.Single(page!.Items);
        Assert.True(page.TotalCount >= 2);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/v1/admin/events?pageSize=51")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/v1/admin/events?status=Nope")).StatusCode);
        Assert.NotEqual(published.EventId, draft.EventId);
    }

    [Fact]
    public async Task Featured_rules()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var organizer = await api.CreateOrganizerAsync();
        var draft = await CreateEventAsync(api.As(organizer), publish: false);
        var live = await CreateEventAsync(api.As(organizer));

        var draftFeature = await admin.PutAsJsonAsync($"/api/v1/admin/events/{draft.EventId}/featured", new SetFeaturedRequest { IsFeatured = true }, Json);
        Assert.Equal(HttpStatusCode.Conflict, draftFeature.StatusCode);
        Assert.Equal("Only published events can be featured.", (await draftFeature.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);

        var featured = await admin.PutAsJsonAsync($"/api/v1/admin/events/{live.EventId}/featured", new SetFeaturedRequest { IsFeatured = true }, Json);
        Assert.Equal(HttpStatusCode.OK, featured.StatusCode);
        Assert.True((await featured.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!.IsFeatured);

        var list = await api.Anonymous().GetFromJsonAsync<PagedResult<EventSummaryDto>>("/api/v1/events?isFeatured=true&pageSize=50", Json);
        Assert.Contains(list!.Items, e => e.EventId == live.EventId);

        // Un-featuring always works, also for a cancelled event.
        (await api.As(organizer).PostAsJsonAsync($"/api/v1/organizer/events/{live.EventId}/cancel", new { reason = "No longer running" }, Json))
            .EnsureSuccessStatusCode();
        var unfeature = await admin.PutAsJsonAsync($"/api/v1/admin/events/{live.EventId}/featured", new SetFeaturedRequest { IsFeatured = false }, Json);
        Assert.Equal(HttpStatusCode.OK, unfeature.StatusCode);
        Assert.False((await unfeature.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!.IsFeatured);

        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync($"/api/v1/admin/events/{live.EventId}/featured",
            new SetFeaturedRequest { IsFeatured = true }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/v1/admin/events/999999/featured",
            new SetFeaturedRequest { IsFeatured = true }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync($"/api/v1/admin/events/{live.EventId}/featured", new { }, Json)).StatusCode);
    }

    // ---------- Dashboards ----------

    [Fact]
    public async Task Organizer_dashboard_has_available_seats_and_category_stats()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var organizer = await api.CreateOrganizerAsync();
        var category = await CreateCategoryAsync(admin);
        var first = await CreateEventAsync(api.As(organizer), capacity: 10, categoryId: category.CategoryId);
        await CreateEventAsync(api.As(organizer), capacity: 5, categoryId: 1);

        var user = api.As(await api.RegisterAsync());
        (await user.PostAsJsonAsync("/api/v1/bookings", new CreateBookingRequest { EventId = first.EventId, SeatCount = 3 }, Json))
            .EnsureSuccessStatusCode();

        var dashboard = await api.As(organizer).GetFromJsonAsync<OrganizerDashboardDto>("/api/v1/organizer/dashboard", Json);
        Assert.Equal(2, dashboard!.TotalEvents);
        Assert.Equal(1, dashboard.TotalBookings);
        Assert.Equal(3, dashboard.TotalSeatsBooked);
        Assert.Equal(7 + 5, dashboard.TotalAvailableSeats);

        var stats = dashboard.CategoryStats.Single(c => c.CategoryId == category.CategoryId);
        Assert.Equal((1, 1, 3, 300m), (stats.Events, stats.ConfirmedBookings, stats.SeatsBooked, stats.Revenue));
        var tech = dashboard.CategoryStats.Single(c => c.CategoryId == 1);
        Assert.Equal((1, 0, 0), (tech.Events, tech.ConfirmedBookings, tech.SeatsBooked));
        Assert.Equal(category.CategoryId, dashboard.CategoryStats[0].CategoryId); // most seats first
    }

    [Fact]
    public async Task Admin_dashboard_counts_the_whole_system()
    {
        var admin = api.As(await api.LoginAdminAsync());
        var before = (await admin.GetFromJsonAsync<AdminDashboardDto>("/api/v1/admin/dashboard", Json))!;

        var organizer = await api.CreateOrganizerAsync();
        var ev = await CreateEventAsync(api.As(organizer), capacity: 10);
        var user = api.As(await api.RegisterAsync());
        (await user.PostAsJsonAsync("/api/v1/bookings", new CreateBookingRequest { EventId = ev.EventId, SeatCount = 2 }, Json))
            .EnsureSuccessStatusCode();

        // Tests in the Api collection run one at a time, so nothing else changes the totals meanwhile.
        var after = (await admin.GetFromJsonAsync<AdminDashboardDto>("/api/v1/admin/dashboard", Json))!;
        Assert.Equal(before.TotalUsers + 2, after.TotalUsers);
        Assert.Equal(before.Organizers + 1, after.Organizers);
        Assert.Equal(before.TotalEvents + 1, after.TotalEvents);
        Assert.Equal(before.UpcomingEvents + 1, after.UpcomingEvents);
        Assert.Equal(before.TotalBookings + 1, after.TotalBookings);
        Assert.Equal(before.TotalSeatsBooked + 2, after.TotalSeatsBooked);
        Assert.Equal(before.TotalRevenue + 200m, after.TotalRevenue);
        Assert.True(after.ActiveUsers <= after.TotalUsers);
        Assert.NotEmpty(after.CategoryStats);
    }

    // ---------- Access ----------

    public static TheoryData<string, string> AdminEndpoints => new()
    {
        { "GET", "/api/v1/admin/dashboard" },
        { "GET", "/api/v1/admin/categories" },
        { "POST", "/api/v1/admin/categories" },
        { "PUT", "/api/v1/admin/categories/1" },
        { "PUT", "/api/v1/admin/categories/1/status" },
        { "GET", "/api/v1/admin/locations" },
        { "POST", "/api/v1/admin/locations" },
        { "PUT", "/api/v1/admin/locations/1" },
        { "PUT", "/api/v1/admin/locations/1/status" },
        { "GET", "/api/v1/admin/events" },
        { "PUT", "/api/v1/admin/events/1/featured" },
    };

    [Theory]
    [MemberData(nameof(AdminEndpoints))]
    public async Task Admin_catalog_endpoints_are_admin_only(string method, string url)
    {
        HttpRequestMessage Request() => new(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Anonymous().SendAsync(Request())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As(await api.RegisterAsync()).SendAsync(Request())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As(await api.CreateOrganizerAsync()).SendAsync(Request())).StatusCode);
    }

    // ---------- helpers ----------

    private static async Task<AdminCategoryDto> CreateCategoryAsync(HttpClient admin)
    {
        var response = await admin.PostAsJsonAsync("/api/v1/admin/categories", new SaveCategoryRequest { Name = Unique("Cat") }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AdminCategoryDto>(Json))!;
    }

    private static async Task<EventDetailsDto> CreateEventAsync(
        HttpClient organizer, int capacity = 50, bool publish = true, int categoryId = 1, string? title = null)
    {
        var request = NewEvent(capacity, publish) with { CategoryId = categoryId, Title = title ?? "Admin catalog test event" };
        var response = await organizer.PostAsJsonAsync("/api/v1/organizer/events", request, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!;
    }

    private static UpdateEventRequest UpdateFrom(EventDetailsDto e) => new()
    {
        Title = e.Title,
        Description = e.Description,
        CategoryId = e.Category.CategoryId,
        LocationId = e.Location.LocationId,
        StartDateTime = e.StartDateTime,
        EndDateTime = e.EndDateTime,
        Capacity = e.Capacity,
        Fee = e.Fee,
        Publish = true,
        RowVersion = e.RowVersion,
    };
}
