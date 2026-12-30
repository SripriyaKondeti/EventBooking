using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace EventBooking.Tests.Mobile;

public class LoginViewModelTests
{
    private readonly IAuthService _auth = Substitute.For<IAuthService>();
    private readonly INavigationService _navigation = Substitute.For<INavigationService>();

    private LoginViewModel CreateSut() => new(_auth, _navigation);

    [Theory]
    [InlineData("", "secret", "Email", "Email is required.")]
    [InlineData("not-an-email", "secret", "Email", "Enter a valid email address.")]
    [InlineData("a@b.com", "", "Password", "Password is required.")]
    public async Task Invalid_input_shows_error_and_does_not_call_the_api(string email, string password, string field, string expected)
    {
        var sut = CreateSut();
        sut.Email = email;
        sut.Password = password;

        await sut.LoginCommand.ExecuteAsync(null);

        Assert.Equal(expected, sut.Errors[field]); // under the field, as on Create Account
        Assert.False(sut.HasError);
        await _auth.DidNotReceiveWithAnyArgs().LoginAsync(default!);
    }

    [Fact]
    public async Task Successful_login_normalises_email_and_goes_home()
    {
        var sut = CreateSut();
        sut.Email = "  Priya@Example.COM ";
        sut.Password = "P@ssw0rd!";

        await sut.LoginCommand.ExecuteAsync(null);

        await _auth.Received(1).LoginAsync(new LoginRequest("priya@example.com", "P@ssw0rd!"));
        await _navigation.Received(1).GoToAsync("//home");
        Assert.False(sut.HasError);
        Assert.Equal(string.Empty, sut.Password);
    }

    [Fact]
    public async Task Api_failure_is_shown_as_error_and_clears_busy()
    {
        _auth.LoginAsync(Arg.Any<LoginRequest>()).ThrowsAsync(new Exception("Invalid email or password."));
        var sut = CreateSut();
        sut.Email = "a@b.com";
        sut.Password = "wrong";

        await sut.LoginCommand.ExecuteAsync(null);

        Assert.Equal("Invalid email or password.", sut.ErrorMessage);
        Assert.False(sut.IsBusy);
        await _navigation.DidNotReceiveWithAnyArgs().GoToAsync(default!);
    }
}
