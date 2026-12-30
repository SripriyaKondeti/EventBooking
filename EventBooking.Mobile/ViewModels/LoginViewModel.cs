using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

public partial class LoginViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public LoginViewModel(IAuthService auth, INavigationService navigation)
    {
        _auth = auth;
        _navigation = navigation;
        Title = "Sign In";
    }

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    /// <summary>Why the user is here, for example "Your session has expired". Null normally.</summary>
    [ObservableProperty]
    public partial string? InfoMessage { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        InfoMessage = query.TryGetValue(NavParams.Message, out var m) ? m as string : null;
        query.Clear(); // don't show it again when coming back to this page
    }

    /// <summary>Shows a message under each field that needs one; returns the first, or null when the form is valid.</summary>
    public string? Validate()
    {
        Errors.Set(nameof(Email), string.IsNullOrWhiteSpace(Email) ? "Email is required."
            : !InputValidator.IsValidEmail(Email) ? "Enter a valid email address." : null);
        Errors.Set(nameof(Password), string.IsNullOrEmpty(Password) ? "Password is required." : null);
        return Errors.First;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        ErrorMessage = null;
        if (Validate() is not null) return;

        UserInfo? user = null;
        var ok = await RunBusyAsync(async () =>
            user = await _auth.LoginAsync(new LoginRequest(Email.Trim().ToLowerInvariant(), Password)));

        if (ok)
        {
            Password = string.Empty;
            InfoMessage = null;
            await _navigation.GoToAsync(AppRoutes.HomeFor(user?.Role));
        }
    }

    [RelayCommand]
    private Task GoToRegisterAsync() => _navigation.GoToAsync(AppRoutes.Register);

    /// <summary>Opens Forgot password with the email typed so far.</summary>
    [RelayCommand]
    private Task GoToForgotPasswordAsync() => _navigation.GoToAsync(AppRoutes.ForgotPassword,
        new Dictionary<string, object> { [NavParams.Email] = Email.Trim() });
}
