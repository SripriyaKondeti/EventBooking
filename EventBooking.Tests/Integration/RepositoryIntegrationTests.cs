using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Tests.Integration;

[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public class RepositoryIntegrationTests(SqlServerFixture db)
{
    [Fact]
    public async Task Seeded_categories_and_venues_are_available()
    {
        await using var context = db.CreateContext();
        var lookups = new LookupRepository(context);

        Assert.Equal(6, (await lookups.GetActiveCategoriesAsync()).Count);
        Assert.Equal(7, (await lookups.GetActiveLocationsAsync()).Count);
    }

    [Fact]
    public async Task Search_returns_only_published_upcoming_events_matching_the_filters()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        await db.AddEventAsync($"Search {tag} Hyderabad", locationId: 1);
        await db.AddEventAsync($"Search {tag} Pune", locationId: 7, startsInDays: 20);
        await db.AddEventAsync($"Search {tag} Draft", EventStatus.Draft);
        await db.AddEventAsync($"Search {tag} Cancelled", EventStatus.Cancelled);
        await db.AddEventAsync($"Search {tag} Ended", startsInDays: -5);

        await using var context = db.CreateContext();
        var events = new EventRepository(context);
        var now = DateTime.UtcNow;

        var (all, total) = await events.SearchAsync(new EventQueryParameters { Keyword = tag }, now);
        Assert.Equal(2, total);
        Assert.Equal([$"Search {tag} Hyderabad", $"Search {tag} Pune"], all.Select(e => e.Title)); // soonest first
        Assert.All(all, e => Assert.NotNull(e.Location));

        var (hyderabad, _) = await events.SearchAsync(new EventQueryParameters { Keyword = tag, City = "Hyderabad" }, now);
        Assert.Equal($"Search {tag} Hyderabad", Assert.Single(hyderabad).Title);

        var (page2, pagedTotal) = await events.SearchAsync(
            new EventQueryParameters { Keyword = tag, Page = 2, PageSize = 1 }, now);
        Assert.Equal(2, pagedTotal);
        Assert.Equal($"Search {tag} Pune", Assert.Single(page2).Title);
    }

    [Fact]
    public async Task Keyword_search_matches_every_word_across_title_venue_city_state_and_organizer()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        await db.AddEventAsync($"Global {tag} One", locationId: 2);   // Shilpakala Vedika, Hyderabad, Telangana
        await db.AddEventAsync($"Global {tag} Two", locationId: 7);   // Auto Cluster Exhibition Centre, Pune, Maharashtra

        await using var context = db.CreateContext();
        var events = new EventRepository(context);
        var now = DateTime.UtcNow;

        async Task<string[]> Titles(string keyword) =>
            [.. (await events.SearchAsync(new EventQueryParameters { Keyword = keyword }, now)).Items.Select(e => e.Title).Order()];

        Assert.Equal([$"Global {tag} One"], await Titles($"{tag} hyderabad"));     // city
        Assert.Equal([$"Global {tag} One"], await Titles($"shilpakala {tag}"));    // venue, any order
        Assert.Equal([$"Global {tag} Two"], await Titles($"{tag} maharashtra"));   // state
        Assert.Equal([$"Global {tag} Two"], await Titles($"{tag} chinchwad"));     // address
        Assert.Equal(2, (await Titles($"{tag} integration")).Length);             // description
        Assert.Empty(await Titles($"{tag} chennai"));                             // every word must match

        var organizer = await context.Users.Where(u => u.UserId == db.OrganizerId).Select(u => u.FullName).SingleAsync();
        Assert.Equal(2, (await Titles($"{tag} {organizer.Split(' ')[0]}")).Length); // organizer name

        var (admin, _) = await events.SearchAllAsync($"{tag} pune", null, null, null, null, null, null, 0, 50);
        Assert.Equal($"Global {tag} Two", Assert.Single(admin).Title);
    }

    [Fact]
    public async Task Keyword_search_ignores_punctuation_and_finds_price_free_featured_and_status()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        await db.AddEventAsync($"{tag} New Year's Street-Food Bash", fee: 1499m);
        await db.AddEventAsync($"{tag} Open Day", fee: 0m);
        await db.AddEventAsync($"{tag} Planning", EventStatus.Draft);

        await using var context = db.CreateContext();
        await context.Events.Where(e => e.Title == $"{tag} Open Day").ExecuteUpdateAsync(s => s.SetProperty(e => e.IsFeatured, true));
        var events = new EventRepository(context);
        var now = DateTime.UtcNow;

        async Task<string[]> Titles(string keyword) =>
            [.. (await events.SearchAsync(new EventQueryParameters { Keyword = keyword }, now)).Items.Select(e => e.Title)];

        Assert.Single(await Titles($"{tag} new years"));         // apostrophe ignored
        Assert.Single(await Titles($"{tag} year's"));
        Assert.Single(await Titles($"{tag} street food"));       // hyphen in the title
        Assert.Single(await Titles($"{tag}-street-food"));       // hyphens in the search
        Assert.Single(await Titles($"{tag} ₹1,499"));            // price, written as shown in the app
        Assert.Equal([$"{tag} Open Day"], await Titles($"{tag} free"));
        Assert.Equal([$"{tag} Open Day"], await Titles($"{tag} featured"));

        var (drafts, _) = await events.SearchAllAsync($"{tag} draft", null, null, null, null, null, null, 0, 50);
        Assert.Equal($"{tag} Planning", Assert.Single(drafts).Title);
    }

    [Fact]
    public async Task Admin_event_list_sorts_by_the_chosen_column_in_either_direction()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        await db.AddEventAsync($"{tag} b", startsInDays: 30, locationId: 7);
        await db.AddEventAsync($"{tag} c", startsInDays: 10, locationId: 1);
        await db.AddEventAsync($"{tag} a", startsInDays: 20, locationId: 5);

        await using var context = db.CreateContext();
        var events = new EventRepository(context);

        async Task<string[]> Titles(AdminEventSortBy sortBy, bool descending) =>
            [.. (await events.SearchAllAsync(tag, null, null, null, null, null, null, 0, 50, sortBy, descending)).Items.Select(e => e.Title[^1..])];

        Assert.Equal(["b", "a", "c"], await Titles(AdminEventSortBy.Date, descending: true));   // default: newest start first
        Assert.Equal(["c", "a", "b"], await Titles(AdminEventSortBy.Date, descending: false));
        Assert.Equal(["a", "b", "c"], await Titles(AdminEventSortBy.Title, descending: false));
        Assert.Equal(["c", "b", "a"], await Titles(AdminEventSortBy.Title, descending: true));
        // Venue: Auto Cluster (7), Chennai Trade Centre (5), HITEX (1)
        Assert.Equal(["b", "a", "c"], await Titles(AdminEventSortBy.Venue, descending: false));
    }

    [Fact]
    public async Task Concurrent_reservations_never_overbook()
    {
        var ev = await db.AddEventAsync("Concurrency test", capacity: 10);

        // 25 requests for 1 seat each, all at the same time, each with its own connection.
        var attempts = Enumerable.Range(0, 25).Select(async _ =>
        {
            await using var context = db.CreateContext();
            return await new EventRepository(context).TryReserveSeatsAsync(ev.EventId, 1, DateTime.UtcNow);
        });
        var results = await Task.WhenAll(attempts);

        Assert.Equal(10, results.Count(ok => ok));

        await using var check = db.CreateContext();
        Assert.Equal(10, (await check.Events.SingleAsync(e => e.EventId == ev.EventId)).BookedSeats);
    }

    [Fact]
    public async Task Reservation_is_refused_for_drafts_and_started_events()
    {
        var draft = await db.AddEventAsync("Draft reserve", EventStatus.Draft);
        var started = await db.AddEventAsync("Started reserve", startsInDays: -1);

        await using var context = db.CreateContext();
        var events = new EventRepository(context);

        Assert.False(await events.TryReserveSeatsAsync(draft.EventId, 1, DateTime.UtcNow));
        Assert.False(await events.TryReserveSeatsAsync(started.EventId, 1, DateTime.UtcNow));
    }

    [Fact]
    public async Task Dates_are_read_back_as_utc()
    {
        var ev = await db.AddEventAsync("UTC check");

        await using var context = db.CreateContext();
        var loaded = await new EventRepository(context).GetDetailsAsync(ev.EventId);

        Assert.Equal(DateTimeKind.Utc, loaded!.StartDateTime.Kind);
        Assert.Equal(DateTimeKind.Utc, loaded.CreatedAt.Kind);
    }
}
