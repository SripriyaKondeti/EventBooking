using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

/// <summary>The Home's sidebar shown beside the pages it opens (Controls/SidebarHost).</summary>
public class SidebarOnPagesTests
{
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private OrganizerDashboardViewModel Organizer() => new(Substitute.For<IOrganizerService>(), _navigation);

    [Fact]
    public void Sidebar_of_another_page_highlights_its_link_and_not_the_dashboard()
    {
        var sut = Organizer();

        sut.ShowAsSidebarOf("Explore Events");

        Assert.False(sut.IsDashboardSelected || sut.IsDetailSelected);
        Assert.Equal(["Explore Events"], sut.Links.Where(l => l.IsCurrent).Select(l => l.Title));
        Assert.True(sut.IsLinksExpanded); // the highlighted link is in view
    }

    [Fact]
    public void Sidebar_of_a_page_without_a_link_highlights_nothing()
    {
        var sut = Organizer();

        sut.ShowAsSidebarOf(null);

        Assert.False(sut.IsDashboardSelected || sut.IsLinksExpanded || sut.Links.Any(l => l.IsCurrent));
    }

    [Fact]
    public void User_sidebar_highlights_the_my_bookings_row()
    {
        var sut = new HomeViewModel(Substitute.For<IEventService>(), Substitute.For<IBookingService>(), Substitute.For<IAuthService>(), _navigation);

        sut.ShowAsSidebarOf("My Bookings");

        Assert.True(sut.IsLinksRowCurrent);
        Assert.False(sut.IsLinksExpanded);
    }

    [Fact]
    public async Task User_sidebar_has_explore_events_highlighted_on_explore()
    {
        var sut = new HomeViewModel(Substitute.For<IEventService>(), Substitute.For<IBookingService>(), Substitute.For<IAuthService>(), _navigation);

        Assert.Equal("Explore Events", sut.StandaloneLink?.Title);
        sut.ShowAsSidebarOf("Explore Events");
        Assert.True(sut.StandaloneLink!.IsCurrent);
        Assert.False(sut.IsLinksRowCurrent);

        sut.StandaloneLink.OpenCommand.Execute(null);
        await _navigation.Received(1).GoToAsync("//explore");
    }

    [Theory]
    [InlineData(HomeSection.Dashboard)]
    [InlineData(HomeSection.Detail)]
    public async Task Choosing_a_home_section_from_another_page_goes_home(HomeSection section)
    {
        var sut = Organizer();
        sut.ShowAsSidebarOf("My Events");
        HomeSection? opened = null;
        sut.GoHome = s => { opened = s; return Task.CompletedTask; };

        await (section == HomeSection.Dashboard ? sut.ShowDashboardCommand : sut.ShowDetailCommand).ExecuteAsync(null);

        Assert.Equal(section, opened);
        Assert.False(sut.IsDetailSelected); // this sidebar stays as it is; the Home shows the section
    }

    [Fact]
    public void Home_opens_on_the_section_chosen_elsewhere()
    {
        var home = Organizer();

        home.Select(HomeSection.Detail);
        Assert.Equal((false, true), (home.IsDashboardSelected, home.IsDetailSelected));

        home.Select(HomeSection.Dashboard);
        Assert.Equal((true, false), (home.IsDashboardSelected, home.IsDetailSelected));
    }

    [Fact]
    public async Task Admin_links_open_from_home_so_pages_do_not_pile_up()
    {
        var admin = new AdminDashboardViewModel(Substitute.For<IAdminService>(), Substitute.For<IEventService>(), _navigation);

        await admin.OpenUsersCommand.ExecuteAsync(null);

        await _navigation.Received(1).GoToAsync("//admin/adminusers");
    }
}

public class FilterListTests
{
    [Fact]
    public void Refilling_a_filter_list_keeps_its_any_item_in_place()
    {
        var list = new System.Collections.ObjectModel.ObservableCollection<string> { "All Cities", "Old" };
        var changes = new List<System.Collections.Specialized.NotifyCollectionChangedAction>();
        list.CollectionChanged += (_, e) => changes.Add(e.Action);

        EventBooking.Mobile.ViewModels.ExploreViewModel.ReplaceAfterAny(list, "All Cities", ["Chennai", "Mumbai"]);

        Assert.Equal(["All Cities", "Chennai", "Mumbai"], list);
        Assert.DoesNotContain(System.Collections.Specialized.NotifyCollectionChangedAction.Reset, changes); // a reset blanks the picker
    }
}
