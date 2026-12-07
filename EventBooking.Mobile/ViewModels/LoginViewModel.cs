using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public LoginViewModel(IAuthService auth, INavigationService navigation)
    {
        _auth = auth;
        _navigation = navigation;
        Title = "Sign in";
    }

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    /// <summary>Returns the first validation error, or null when the form is valid.</summary>
    public string? Validate()
    {
        if (!InputValidator.IsValidEmail(Email)) return "Enter a valid email address.";
        if (string.IsNullOrEmpty(Password)) return "Enter your password.";
        return null;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        ErrorMessage = Validate();
        if (HasError) return;

        var ok = await RunBusyAsync(() =>
            _auth.LoginAsync(new LoginRequest(Email.Trim().ToLowerInvariant(), Password)));

        if (ok)
        {
            Password = string.Empty;
            await _navigation.GoToAsync($"//{AppRoutes.Home}");
        }
    }

    [RelayCommand]
    private Task GoToRegisterAsync() => _navigation.GoToAsync(AppRoutes.Register);
}
