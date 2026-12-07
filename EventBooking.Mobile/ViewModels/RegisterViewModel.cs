using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

public partial class RegisterViewModel : BaseViewModel
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public RegisterViewModel(IAuthService auth, INavigationService navigation)
    {
        _auth = auth;
        _navigation = navigation;
        Title = "Create account";
    }

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PhoneNumber { get; set; }

    [ObservableProperty]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfirmPassword { get; set; } = string.Empty;

    public string? Validate()
    {
        var name = FullName.Trim();
        if (name.Length is < 2 or > 100) return "Enter your full name (2 to 100 characters).";
        if (!InputValidator.IsValidEmail(Email)) return "Enter a valid email address.";
        if (!InputValidator.IsValidPhone(PhoneNumber)) return "Enter a valid phone number.";
        if (Password.Length < InputValidator.MinPasswordLength)
            return $"Password must be at least {InputValidator.MinPasswordLength} characters.";
        if (Password != ConfirmPassword) return "Passwords do not match.";
        return null;
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        ErrorMessage = Validate();
        if (HasError) return;

        var phone = string.IsNullOrWhiteSpace(PhoneNumber) ? null : PhoneNumber.Trim();
        var ok = await RunBusyAsync(() => _auth.RegisterAsync(
            new RegisterRequest(FullName.Trim(), Email.Trim().ToLowerInvariant(), Password, phone)));

        if (ok)
        {
            Password = ConfirmPassword = string.Empty;
            await _navigation.GoToAsync($"//{AppRoutes.Home}");
        }
    }

    [RelayCommand]
    private Task GoToLoginAsync() => _navigation.GoBackAsync();
}
