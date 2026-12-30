using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using NSubstitute;

namespace EventBooking.Tests.Mobile;

/// <summary>Messages under the form fields, as on Create Account (Helpers/FormErrors).</summary>
public class FormValidationTests
{
    private readonly IOrganizerService _organizer = Substitute.For<IOrganizerService>();

    private EventEditorViewModel ValidEvent() => new(
        Substitute.For<IEventService>(), _organizer, Substitute.For<INavigationService>(), Substitute.For<IDialogService>())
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

    [Fact]
    public void An_empty_event_form_marks_every_required_field()
    {
        var sut = ValidEvent();
        sut.EventTitle = sut.Description = "";
        sut.SelectedCategory = null;
        sut.SelectedLocation = null;
        sut.CapacityText = "";
        sut.FeeText = "";

        sut.Validate();

        Assert.Equal("Title is required.", sut.Errors[nameof(sut.EventTitle)]);
        Assert.Equal("Description is required.", sut.Errors[nameof(sut.Description)]);
        Assert.Equal("Choose a category.", sut.Errors[nameof(sut.SelectedCategory)]);
        Assert.Equal("Choose a venue.", sut.Errors[nameof(sut.SelectedLocation)]);
        Assert.Equal("Capacity is required.", sut.Errors[nameof(sut.CapacityText)]);
        Assert.Equal("Fee is required (enter 0 for a free event).", sut.Errors[nameof(sut.FeeText)]);
        Assert.Null(sut.Errors[nameof(sut.BannerImageUrl)]); // optional
    }

    [Theory]
    [InlineData("abc", "Enter a whole number of seats.")]
    [InlineData("2.5", "Enter a whole number of seats.")]
    [InlineData("0", "Capacity must be between 1 and")] // then the maximum, written the local way (1,00,000 in India)
    [InlineData("300", null)]
    public void Capacity_box_must_hold_a_whole_number(string typed, string? expected)
    {
        var sut = ValidEvent();
        sut.CapacityText = typed;

        sut.Validate();

        if (expected is null) Assert.Null(sut.Errors[nameof(sut.CapacityText)]);
        else Assert.StartsWith(expected, sut.Errors[nameof(sut.CapacityText)]);
    }

    [Fact]
    public void Typed_numbers_reach_the_saved_values_and_loaded_values_fill_the_boxes()
    {
        var sut = ValidEvent();

        sut.CapacityText = "450";
        sut.FeeText = "499.50";
        Assert.Equal((450, 499.50m), (sut.Capacity, sut.Fee));

        sut.Capacity = 80;
        Assert.Equal("80", sut.CapacityText);
    }

    [Fact]
    public async Task An_invalid_event_is_not_saved_and_the_bar_says_why()
    {
        var sut = ValidEvent();
        sut.EventTitle = "";

        await sut.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Please fix the fields marked in red.", sut.ErrorMessage);
        await _organizer.DidNotReceiveWithAnyArgs().CreateEventAsync(default!);
    }

    [Fact]
    public void Changing_a_start_time_clears_the_date_messages()
    {
        var sut = ValidEvent();
        sut.EndDate = sut.StartDate.AddDays(-1);
        sut.Validate();
        Assert.NotNull(sut.Errors[EventEditorViewModel.EndField]);

        sut.StartTime = TimeSpan.FromHours(9);

        Assert.Null(sut.Errors[EventEditorViewModel.EndField]);
    }

    [Fact]
    public void Profile_form_marks_name_and_phone()
    {
        var sut = new ProfileViewModel(Substitute.For<IAuthService>()) { FullName = "", PhoneNumber = "abc" };

        sut.Validate();

        Assert.Equal(("Full name is required.", "Enter a valid phone number."),
            (sut.Errors[nameof(sut.FullName)], sut.Errors[nameof(sut.PhoneNumber)]));
    }

    [Fact]
    public void A_new_password_clears_the_do_not_match_message()
    {
        var sut = new ChangePasswordViewModel(Substitute.For<IAuthService>(), Substitute.For<INavigationService>(), Substitute.For<IDialogService>())
        {
            CurrentPassword = "old", NewPassword = "NewPassw0rd", ConfirmPassword = "Other1234",
        };
        sut.Validate();
        Assert.Equal("Passwords do not match.", sut.Errors[nameof(sut.ConfirmPassword)]);

        sut.NewPassword = "Other1234";

        Assert.Null(sut.Errors[nameof(sut.ConfirmPassword)]);
    }
}
