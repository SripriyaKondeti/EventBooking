using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

public class MyBookingsViewModelTests
{
    [Fact]
    public async Task Tabs_filter_and_sort_bookings()
    {
        var bookings = Substitute.For<IBookingService>();
        bookings.GetMyBookingsAsync().Returns(
        [
            TestData.Summary(1, BookingDisplayStatus.Upcoming, daysFromNow: 20),
            TestData.Summary(2, BookingDisplayStatus.Upcoming, daysFromNow: 5),
            TestData.Summary(3, BookingDisplayStatus.Completed, daysFromNow: -30),
            TestData.Summary(4, BookingDisplayStatus.Completed, daysFromNow: -2),
        ]);
        var sut = new MyBookingsViewModel(bookings, Substitute.For<INavigationService>());

        await sut.LoadCommand.ExecuteAsync(null);
        Assert.Equal([2, 1], sut.Bookings.Select(b => b.BookingId));

        sut.SelectedFilter = BookingDisplayStatus.Completed;
        Assert.Equal([4, 3], sut.Bookings.Select(b => b.BookingId));

        sut.SelectedFilter = BookingDisplayStatus.Cancelled;
        Assert.Empty(sut.Bookings);
        Assert.True(sut.IsEmpty);
    }
}
