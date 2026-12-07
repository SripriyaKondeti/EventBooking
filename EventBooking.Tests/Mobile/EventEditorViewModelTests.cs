using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

public class EventEditorViewModelTests
{
    private static EventEditorViewModel CreateValidSut()
    {
        var sut = new EventEditorViewModel(
            Substitute.For<IEventService>(), Substitute.For<IOrganizerService>(),
            Substitute.For<INavigationService>(), Substitute.For<IDialogService>())
        {
            EventTitle = "Tech Summit",
            Description = "A full day of technology talks.",
            SelectedCategory = new EventCategory(1, "Technology", null, null),
            SelectedLocation = new EventLocation(1, "Hyderabad", "HITEX", "Kondapur", null),
            StartDate = DateTime.Today.AddDays(30),
            StartTime = TimeSpan.FromHours(10),
            EndDate = DateTime.Today.AddDays(30),
            EndTime = TimeSpan.FromHours(17),
            Capacity = 200,
            Fee = 0,
        };
        return sut;
    }

    [Fact]
    public void Valid_form_has_no_error() => Assert.Null(CreateValidSut().Validate());

    [Fact]
    public void End_must_be_after_start()
    {
        var sut = CreateValidSut();
        sut.EndTime = TimeSpan.FromHours(9);
        Assert.Equal("End date and time must be after the start.", sut.Validate());
    }

    [Fact]
    public void Start_must_be_in_the_future()
    {
        var sut = CreateValidSut();
        Assert.Equal("The event must start in the future.", sut.Validate(utcNow: sut.StartUtc.AddMinutes(1)));
    }

    [Fact]
    public void Editing_cannot_lower_capacity_below_booked_seats()
    {
        var sut = CreateValidSut();
        sut.EventId = 5;
        sut.BookedSeats = 120;
        sut.Capacity = 100;

        Assert.Equal("Capacity can't be lower than the 120 seats already booked.", sut.Validate());
    }

    [Fact]
    public void Banner_url_must_be_http()
    {
        var sut = CreateValidSut();
        sut.BannerImageUrl = "ftp://example.com/banner.png";
        Assert.Equal("Banner image must be a valid http(s) URL.", sut.Validate());
    }
}
