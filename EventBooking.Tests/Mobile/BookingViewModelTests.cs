using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

public class BookingViewModelTests
{
    private readonly IBookingService _bookings = Substitute.For<IBookingService>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private BookingViewModel CreateSut(EventDetails details)
    {
        var sut = new BookingViewModel(_bookings, _navigation);
        sut.ApplyQueryAttributes(new Dictionary<string, object> { [NavParams.Event] = details });
        return sut;
    }

    [Theory]
    [InlineData(50, 10)] // per-booking limit
    [InlineData(3, 3)]   // seats left
    [InlineData(0, 0)]   // sold out
    public void Max_seats_is_the_lower_of_the_limit_and_seats_left(int available, int expectedMax)
    {
        var sut = CreateSut(TestData.Event(availableSeats: available));
        Assert.Equal(expectedMax, sut.MaxSeats);
    }

    [Fact]
    public void Stepper_stays_within_one_and_max_and_updates_total()
    {
        var sut = CreateSut(TestData.Event(availableSeats: 2, fee: 300m));

        Assert.Equal(1, sut.SeatCount);
        Assert.False(sut.DecreaseSeatsCommand.CanExecute(null));

        sut.IncreaseSeatsCommand.Execute(null);
        Assert.Equal(2, sut.SeatCount);
        Assert.Equal(600m, sut.TotalAmount);
        Assert.False(sut.IncreaseSeatsCommand.CanExecute(null));
    }

    [Fact]
    public void Sold_out_event_cannot_be_confirmed()
    {
        var sut = CreateSut(TestData.Event(availableSeats: 0));
        Assert.False(sut.ConfirmBookingCommand.CanExecute(null));
    }

    [Fact]
    public async Task Confirm_creates_booking_and_opens_confirmation()
    {
        var booking = TestData.Booking(seats: 3);
        _bookings.CreateAsync(Arg.Any<CreateBookingRequest>()).Returns(booking);
        var sut = CreateSut(TestData.Event());
        sut.SeatCount = 3;

        await sut.ConfirmBookingCommand.ExecuteAsync(null);

        await _bookings.Received(1).CreateAsync(new CreateBookingRequest(7, 3));
        await _navigation.Received(1).GoToAsync(AppRoutes.BookingConfirmation,
            Arg.Is<IDictionary<string, object>>(d => d[NavParams.Booking] == (object)booking));
    }
}
