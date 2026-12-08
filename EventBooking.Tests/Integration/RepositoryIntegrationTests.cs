using EventBooking.Data.Repositories;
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
