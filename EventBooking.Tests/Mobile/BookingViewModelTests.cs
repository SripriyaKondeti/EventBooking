using System.Net;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.Services.Api;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

public class BookingViewModelTests
{
    private readonly IBookingService _bookings = Substitute.For<IBookingService>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();
    private readonly IEventService _events = Substitute.For<IEventService>();

    public BookingViewModelTests()
    {
        // The review dialog is accepted unless a test says otherwise.
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(true);
    }

    private BookingViewModel CreateSut(EventDetails details)
    {
        var sut = new BookingViewModel(_bookings, _navigation, _dialogs, _events);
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

    [Fact]
    public async Task Backing_out_of_the_review_books_nothing()
    {
        _dialogs.ConfirmAsync(default!, default!, default!, default!).ReturnsForAnyArgs(false);
        var sut = CreateSut(TestData.Event());

        await sut.ConfirmBookingCommand.ExecuteAsync(null);

        await _bookings.DidNotReceiveWithAnyArgs().CreateAsync(default!);
    }

    [Fact]
    public async Task Sold_out_meanwhile_shows_the_reason_and_reloads_the_seats()
    {
        _bookings.CreateAsync(Arg.Any<CreateBookingRequest>())
            .Returns<BookingDetails>(_ => throw new ApiException("Only 1 seat(s) left.", HttpStatusCode.Conflict));
        _events.GetEventAsync(7).Returns(TestData.Event(availableSeats: 1));
        var sut = CreateSut(TestData.Event(availableSeats: 5));
        sut.SeatCount = 3;

        await sut.ConfirmBookingCommand.ExecuteAsync(null);

        Assert.Equal("Only 1 seat(s) left.", sut.ErrorMessage);
        Assert.Equal(1, sut.MaxSeats);
        Assert.Equal(1, sut.SeatCount);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!, default);
    }

    [Fact]
    public async Task Other_errors_do_not_reload()
    {
        _bookings.CreateAsync(Arg.Any<CreateBookingRequest>())
            .Returns<BookingDetails>(_ => throw new ApiException(ApiException.NetworkMessage));
        var sut = CreateSut(TestData.Event());

        await sut.ConfirmBookingCommand.ExecuteAsync(null);

        Assert.Equal(ApiException.NetworkMessage, sut.ErrorMessage);
        await _events.DidNotReceiveWithAnyArgs().GetEventAsync(default);
    }
}
