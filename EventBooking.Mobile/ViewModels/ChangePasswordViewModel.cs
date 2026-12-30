using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Change password. The API signs out every other device; this one gets new tokens.</summary>
public partial class ChangePasswordViewModel : BaseViewModel
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    public ChangePasswordViewModel(IAuthService auth, INavigationService navigation, IDialogService dialogs)
    {
        _auth = auth;
        _navigation = navigation;
        _dialogs = dialogs;
        Title = "Change Password";
    }

    [ObservableProperty]
    public partial string CurrentPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfirmPassword { get; set; } = string.Empty;

    // A new password makes the "do not match" message out of date.
    partial void OnNewPasswordChanged(string value) => Errors.Clear(nameof(ConfirmPassword));

    /// <summary>Shows a message under each field that needs one; returns the first, or null when the form is valid.</summary>
    public string? Validate()
    {
        Errors.Set(nameof(CurrentPassword), string.IsNullOrEmpty(CurrentPassword) ? "Current password is required." : null);
        Errors.Set(nameof(NewPassword), string.IsNullOrEmpty(NewPassword) ? "New password is required."
            : NewPassword.Length < InputValidator.MinPasswordLength ? $"Use at least {InputValidator.MinPasswordLength} characters."
            : NewPassword.Length > InputValidator.MaxPasswordLength ? $"Use no more than {InputValidator.MaxPasswordLength} characters."
            : NewPassword == CurrentPassword ? "Must be different from your current password." : null);
        Errors.Set(nameof(ConfirmPassword), string.IsNullOrEmpty(ConfirmPassword) ? "Please confirm your new password."
            : NewPassword != ConfirmPassword ? "Passwords do not match." : null);
        return Errors.First;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        if (Validate() is not null) return;

        var ok = await RunBusyAsync(() =>
            _auth.ChangePasswordAsync(new ChangePasswordRequest(CurrentPassword, NewPassword)));

        CurrentPassword = string.Empty;
        if (!ok) return;

        NewPassword = ConfirmPassword = string.Empty;
        await _dialogs.ShowAlertAsync("Password Changed", "Your password was changed. Other devices have been signed out.");
        await _navigation.GoBackAsync();
    }
}
