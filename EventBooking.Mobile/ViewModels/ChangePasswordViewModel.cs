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
        Title = "Change password";
    }

    [ObservableProperty]
    public partial string CurrentPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewPassword { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ConfirmPassword { get; set; } = string.Empty;

    public string? Validate()
    {
        if (string.IsNullOrEmpty(CurrentPassword)) return "Enter your current password.";
        if (NewPassword.Length < InputValidator.MinPasswordLength)
            return $"The new password must be at least {InputValidator.MinPasswordLength} characters.";
        if (NewPassword.Length > 100) return "The new password can't be longer than 100 characters.";
        if (NewPassword == CurrentPassword) return "The new password must be different from the current one.";
        if (NewPassword != ConfirmPassword) return "The new passwords do not match.";
        return null;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = Validate();
        if (HasError) return;

        var ok = await RunBusyAsync(() =>
            _auth.ChangePasswordAsync(new ChangePasswordRequest(CurrentPassword, NewPassword)));

        CurrentPassword = string.Empty;
        if (!ok) return;

        NewPassword = ConfirmPassword = string.Empty;
        await _dialogs.ShowAlertAsync("Password changed", "Your password was changed. Other devices have been signed out.");
        await _navigation.GoBackAsync();
    }
}
