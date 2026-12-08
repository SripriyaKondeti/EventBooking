using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Business.Services;
using EventBooking.Data.Repositories;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using NSubstitute;

namespace EventBooking.Tests.Business;

public class EventServiceTests
{
    private readonly IEventRepository _events = Substitute.For<IEventRepository>();

    private EventService CreateSut() => new(_events, new FixedTimeProvider(Build.Now));

    public static TheoryData<string, bool> DraftViewers => new()
    {
        { "anonymous", false },
        { "other user", false },
        { "organizer", true },
        { "admin", true },
    };

    [Theory]
    [MemberData(nameof(DraftViewers))]
    public async Task Drafts_are_visible_only_to_their_organizer_and_admins(string viewer, bool canSee)
    {
        _events.GetDetailsAsync(7).Returns(Build.Event(status: EventStatus.Draft));
        Actor? actor = viewer switch
        {
            "other user" => new Actor(Build.UserId, UserRole.User),
            "organizer" => new Actor(Build.OrganizerId, UserRole.Organizer),
            "admin" => new Actor(Build.AdminId, UserRole.Admin),
            _ => null,
        };

        if (canSee)
            Assert.Equal(EventStatus.Draft, (await CreateSut().GetByIdAsync(7, actor)).Status);
        else
            await Assert.ThrowsAsync<NotFoundException>(() => CreateSut().GetByIdAsync(7, actor));
    }

    [Fact]
    public async Task Details_show_whether_the_event_can_be_booked()
    {
        _events.GetDetailsAsync(1).Returns(Build.Event(id: 1, capacity: 10, bookedSeats: 10));
        _events.GetDetailsAsync(2).Returns(Build.Event(id: 2, capacity: 10, bookedSeats: 4));

        var soldOut = await CreateSut().GetByIdAsync(1, null);
        var open = await CreateSut().GetByIdAsync(2, null);

        Assert.False(soldOut.IsBookable);
        Assert.True(open.IsBookable);
        Assert.Equal(6, open.AvailableSeats);
    }

    [Fact]
    public async Task Search_rejects_from_after_to()
    {
        var query = new EventQueryParameters { From = Build.Now.AddDays(5), To = Build.Now };
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateSut().SearchAsync(query));
    }

    [Fact]
    public async Task Search_caps_the_page_size_and_maps_results()
    {
        _events.SearchAsync(Arg.Any<EventQueryParameters>(), Build.Now)
            .Returns(([Build.Event()], 120));

        var result = await CreateSut().SearchAsync(new EventQueryParameters { Page = 0, PageSize = 500 });

        await _events.Received(1).SearchAsync(
            Arg.Is<EventQueryParameters>(q => q.Page == 1 && q.PageSize == EventService.MaxPageSize), Build.Now);
        Assert.Equal(120, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasNextPage);
        Assert.Equal("Hyderabad", Assert.Single(result.Items).City);
    }
}
