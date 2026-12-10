using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EventBooking.Models.DTOs.Common;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using static EventBooking.Tests.Api.ApiFactory;

namespace EventBooking.Tests.Api;

/// Event listing, details and organizer event management, plus the response format itself.
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public class EventApiTests(ApiFactory api)
{
    [Fact]
    public async Task Organizer_creates_an_event_and_it_appears_in_the_public_list()
    {
        var organizer = await api.CreateOrganizerAsync();
        var response = await api.As(organizer).PostAsJsonAsync("/api/v1/organizer/events", NewEvent(capacity: 40), Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!;
        Assert.Equal($"/api/v1/events/{created.EventId}", response.Headers.Location!.AbsolutePath);
        Assert.Equal(EventStatus.Published, created.Status);
        Assert.Equal(organizer.User.UserId, created.OrganizerId);

        var page = await api.Anonymous().GetFromJsonAsync<PagedResult<EventSummaryDto>>(
            "/api/v1/events?keyword=API%20test&pageSize=50", Json);
        Assert.Contains(page!.Items, e => e.EventId == created.EventId);

        var mine = await api.As(organizer).GetFromJsonAsync<List<EventSummaryDto>>("/api/v1/organizer/events", Json);
        Assert.Contains(mine!, e => e.EventId == created.EventId);
    }

    [Fact]
    public async Task Drafts_are_hidden_from_the_public_but_visible_to_their_organizer()
    {
        var organizer = await api.CreateOrganizerAsync();
        var draft = await api.CreateEventAsync(organizer, publish: false);

        Assert.Equal(HttpStatusCode.NotFound, (await api.Anonymous().GetAsync($"/api/v1/events/{draft.EventId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await api.As(await api.RegisterAsync()).GetAsync($"/api/v1/events/{draft.EventId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.As(organizer).GetAsync($"/api/v1/events/{draft.EventId}")).StatusCode);
    }

    [Fact]
    public async Task Event_validation_errors_return_400()
    {
        var organizer = api.As(await api.CreateOrganizerAsync());
        var valid = NewEvent();

        var endBeforeStart = await organizer.PostAsJsonAsync("/api/v1/organizer/events",
            valid with { EndDateTime = valid.StartDateTime.AddHours(-1) }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, endBeforeStart.StatusCode);
        Assert.Contains("EndDateTime", (await endBeforeStart.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json))!.Errors.Keys);

        var inThePast = await organizer.PostAsJsonAsync("/api/v1/organizer/events",
            valid with { StartDateTime = DateTime.UtcNow.AddDays(-2), EndDateTime = DateTime.UtcNow.AddDays(-1) }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, inThePast.StatusCode);
        Assert.Equal("The event must start in the future.",
            (await inThePast.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Detail);

        var zeroCapacity = await organizer.PostAsJsonAsync("/api/v1/organizer/events", valid with { Capacity = 0 }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, zeroCapacity.StatusCode);

        var badSearch = await api.Anonymous().GetAsync("/api/v1/events?pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, badSearch.StatusCode);
    }

    [Fact]
    public async Task Update_with_a_stale_row_version_returns_409()
    {
        var organizer = await api.CreateOrganizerAsync();
        var ev = await api.CreateEventAsync(organizer);
        var client = api.As(organizer);

        UpdateEventRequest Edit(int capacity) => new()
        {
            Title = ev.Title, Description = ev.Description,
            CategoryId = ev.Category.CategoryId, LocationId = ev.Location.LocationId,
            StartDateTime = ev.StartDateTime, EndDateTime = ev.EndDateTime,
            Capacity = capacity, Fee = ev.Fee, Publish = true, RowVersion = ev.RowVersion,
        };

        var first = await client.PutAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}", Edit(60), Json);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(60, (await first.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!.Capacity);

        var stale = await client.PutAsJsonAsync($"/api/v1/organizer/events/{ev.EventId}", Edit(70), Json);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    [Fact]
    public async Task Responses_use_camelCase_string_enums_and_utc_dates()
    {
        var ev = await api.CreateEventAsync(await api.CreateOrganizerAsync());

        using var json = JsonDocument.Parse(await api.Anonymous().GetStringAsync($"/api/v1/events/{ev.EventId}"));
        var root = json.RootElement;

        Assert.Equal("Published", root.GetProperty("status").GetString());
        Assert.EndsWith("Z", root.GetProperty("startDateTime").GetString());
        Assert.True(root.TryGetProperty("isBookable", out _));
        Assert.True(root.GetProperty("location").TryGetProperty("venueName", out _));
    }

    [Fact]
    public async Task Errors_are_problem_details_with_a_trace_id()
    {
        var response = await api.Anonymous().GetAsync("/api/v1/events/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Event not found.", json.RootElement.GetProperty("detail").GetString());
        Assert.True(json.RootElement.TryGetProperty("traceId", out _));
    }

    [Theory]
    [InlineData("/api/v1/events/null")]
    [InlineData("/api/v1/no-such-endpoint")]
    public async Task Unknown_urls_return_404_not_401(string url)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await api.Anonymous().GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task The_OpenAPI_document_lists_the_endpoints_and_the_Bearer_scheme()
    {
        var document = await api.Anonymous().GetStringAsync("/openapi/v1.json");

        Assert.Contains("/api/v1/bookings/{bookingId}/cancel", document);
        Assert.Contains("/api/v1/organizer/events/{eventId}/attendees", document);
        Assert.Contains("\"bearerFormat\": \"JWT\"", document);
    }
}
