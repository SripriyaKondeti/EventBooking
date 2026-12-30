using EventBooking.Mobile.Controls;

namespace EventBooking.Tests.Mobile;

public class DashboardPolishTests
{
    [Theory]
    [InlineData(100, 60, "40%")]
    [InlineData(800, 799, "<1%")]
    [InlineData(800, 800, "0%")]
    [InlineData(300, 0, "100%")]
    [InlineData(0, 0, "0%")]
    public void Booked_percentage_is_rounded_and_never_shows_0_when_seats_are_booked(int capacity, int available, string expected)
    {
        var ev = TestData.EventSummary(1, DateTime.UtcNow.AddDays(3)) with { Capacity = capacity, AvailableSeats = available };

        Assert.Equal(expected, ev.BookedPercentText);
    }

    [Theory]
    [InlineData(6, "Good morning")]
    [InlineData(11, "Good morning")]
    [InlineData(12, "Good afternoon")]
    [InlineData(16, "Good afternoon")]
    [InlineData(17, "Good evening")]
    [InlineData(23, "Good evening")]
    public void Greeting_follows_the_time_of_day(int hour, string expected)
    {
        Assert.Equal(expected, WelcomeHeader.GreetingFor(new DateTime(2026, 12, 30, hour, 0, 0)));
    }

    [Fact]
    public void Booking_bar_turns_amber_then_red_as_an_event_fills()
    {
        var normal = FillBar.ColorFor(0.2);

        Assert.Equal(normal, FillBar.ColorFor(0.59));
        Assert.NotEqual(normal, FillBar.ColorFor(0.6));
        Assert.NotEqual(FillBar.ColorFor(0.6), FillBar.ColorFor(0.9));
        Assert.Equal(FillBar.ColorFor(0.9), FillBar.ColorFor(1));
    }
}
