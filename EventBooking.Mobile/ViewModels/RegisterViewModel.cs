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
        Title = "Create Account";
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

    [ObservableProperty]
    public partial string? FullNameError { get; set; }

    [ObservableProperty]
    public partial string? EmailError { get; set; }

    [ObservableProperty]
    public partial string? PhoneNumberError { get; set; }

    [ObservableProperty]
    public partial string? PasswordError { get; set; }

    [ObservableProperty]
    public partial string? ConfirmPasswordError { get; set; }

    partial void OnFullNameChanged(string value) => FullNameError = null;

    partial void OnEmailChanged(string value) => EmailError = null;

    partial void OnPhoneNumberChanged(string? value) => PhoneNumberError = null;

    partial void OnPasswordChanged(string value)
    {
        PasswordError = null;
        ConfirmPasswordError = null;
    }

    partial void OnConfirmPasswordChanged(string value) => ConfirmPasswordError = null;

    public bool Validate()
    {
        var name = FullName.Trim();
        FullNameError = string.IsNullOrWhiteSpace(FullName)
            ? "Full name is required."
            : name.Length is < 2 or > 100 ? "Enter 2 to 100 characters." : null;

        EmailError = string.IsNullOrWhiteSpace(Email)
            ? "Email is required."
            : !InputValidator.IsValidEmail(Email) || Email.Trim().Length > 256
                ? "Enter a valid email address." : null;

        PhoneNumberError = InputValidator.IsValidPhone(PhoneNumber)
            ? null : "Enter a valid phone number.";

        PasswordError = string.IsNullOrEmpty(Password)
            ? "Password is required."
            : Password.Length < InputValidator.MinPasswordLength
                ? $"Use at least {InputValidator.MinPasswordLength} characters."
                : Password.Length > InputValidator.MaxPasswordLength
                    ? $"Use no more than {InputValidator.MaxPasswordLength} characters." : null;

        ConfirmPasswordError = string.IsNullOrEmpty(ConfirmPassword)
            ? "Please confirm your password."
            : Password != ConfirmPassword ? "Passwords do not match." : null;

        return FullNameError is null && EmailError is null && PhoneNumberError is null
               && PasswordError is null && ConfirmPasswordError is null;
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        ErrorMessage = null;
        if (!Validate()) return;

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
