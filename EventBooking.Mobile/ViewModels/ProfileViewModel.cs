using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>View and edit the profile (name, phone). Opened from the account menu.</summary>
public partial class ProfileViewModel : BaseViewModel
{
    private readonly IAuthService _auth;

    public ProfileViewModel(IAuthService auth)
    {
        _auth = auth;
        Title = "My Details";
    }

    [ObservableProperty]
    public partial UserInfo? User { get; set; }

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PhoneNumber { get; set; }

    [ObservableProperty]
    public partial bool IsEditing { get; set; }

    /// <summary>Shows a message under each field that needs one; returns the first, or null when the form is valid.</summary>
    public string? Validate()
    {
        Errors.Set(nameof(FullName), string.IsNullOrWhiteSpace(FullName) ? "Full name is required."
            : FullName.Trim().Length is < 2 or > 100 ? "Enter 2 to 100 characters." : null);
        Errors.Set(nameof(PhoneNumber), InputValidator.IsValidPhone(PhoneNumber) ? null : "Enter a valid phone number.");
        return Errors.First;
    }

    [RelayCommand]
    private Task LoadAsync() => RunBusyAsync(async () => Show(await _auth.GetProfileAsync()));

    [RelayCommand]
    private void Edit()
    {
        if (User is not null) Show(User);
        IsEditing = true;
        ErrorMessage = null;
        Errors.ClearAll();
        SuccessMessage = null;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        if (User is not null) Show(User);
        IsEditing = false;
        ErrorMessage = null;
        Errors.ClearAll();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        if (Validate() is not null) return;

        var phone = string.IsNullOrWhiteSpace(PhoneNumber) ? null : PhoneNumber.Trim();
        var ok = await RunBusyAsync(async () =>
            Show(await _auth.UpdateProfileAsync(new UpdateProfileRequest(FullName.Trim(), phone))));

        if (ok)
        {
            IsEditing = false;
            SuccessMessage = "Profile saved.";
        }
    }

    private void Show(UserInfo user)
    {
        User = user;
        FullName = user.FullName;
        PhoneNumber = user.PhoneNumber;
    }
}
