using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;

namespace EventBooking.Tests.Mobile;

public class GlobalSearchTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_search_matches_everything(string? text) =>
        Assert.True(GlobalSearch.Matches(GlobalSearch.Terms(text), "Jazz Night"));

    [Fact]
    public void Terms_are_split_on_whitespace()
    {
        Assert.Equal(["music", "hyderabad"], GlobalSearch.Terms("  music   hyderabad "));
    }

    [Theory]
    [InlineData("jazz")]                // title
    [InlineData("HYDERABAD")]           // another field, case ignored
    [InlineData("jazz hyderabad")]      // words found in different fields
    [InlineData("hyderabad jazz")]      // order doesn't matter
    [InlineData("booking confirmed")]   // enum shown as words
    public void Every_word_must_be_found_in_some_field(string text) =>
        Assert.True(GlobalSearch.Matches(GlobalSearch.Terms(text),
            "Jazz Night", "Shilpakala Vedika", "Hyderabad", null, GlobalSearch.Text(NotificationType.BookingConfirmed)));

    [Theory]
    [InlineData("rock")]
    [InlineData("jazz pune")]           // one word matches, the other doesn't
    public void Fails_when_a_word_is_missing(string text) =>
        Assert.False(GlobalSearch.Matches(GlobalSearch.Terms(text), "Jazz Night", "Hyderabad", null));

    [Theory]
    [InlineData("feb")]
    [InlineData("february")]
    [InlineData("14 feb")]
    [InlineData("sunday")]
    [InlineData("2027")]
    [InlineData("14/02/2027")]
    public void Dates_can_be_searched_as_text(string text)
    {
        var date = new DateTime(2027, 2, 14, 18, 30, 0, DateTimeKind.Local);
        Assert.True(GlobalSearch.Matches(GlobalSearch.Terms(text), GlobalSearch.Date(date)));
    }

    [Theory]
    [InlineData("new years", "Midnight Glow New Year's Bash")]      // apostrophe ignored in the field
    [InlineData("valentine's", "Valentines Day Special")]           // and in the search text
    [InlineData("valentine’s", "Valentine's Acoustic Evening")]     // typographic apostrophe
    [InlineData("street-food", "Hyderabad Street Food Night")]      // punctuation splits words
    [InlineData("₹1,499", "1499")]                                  // currency and thousands separator
    [InlineData("sai@eventbooking", "sai@eventbooking.local")]      // email parts
    public void Punctuation_does_not_stop_a_match(string text, string field) =>
        Assert.True(GlobalSearch.Matches(GlobalSearch.Terms(text), field));

    [Fact]
    public void Amounts_and_numbers_are_searchable_as_digits()
    {
        Assert.Equal("1499", GlobalSearch.Amount(1499.00m));
        Assert.Equal("249.5", GlobalSearch.Amount(249.50m));
        Assert.True(GlobalSearch.Matches(GlobalSearch.Terms("free"), GlobalSearch.Amount(0m)));
        Assert.Equal("12", GlobalSearch.Number(12));
    }

    [Fact]
    public void Status_text_is_searchable()
    {
        Assert.Equal("Active", GlobalSearch.Active(true));
        Assert.Equal("Inactive", GlobalSearch.Active(false));
        Assert.Null(GlobalSearch.Date((DateTime?)null));
    }
}
