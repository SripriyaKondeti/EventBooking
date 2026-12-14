using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>View and edit the profile (name, phone), with links to notifications, password and sign out.</summary>
public partial class ProfileViewModel : BaseViewModel
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly INotificationService _notifications;

    public ProfileViewModel(IAuthService auth, INavigationService navigation, IDialogService dialogs, INotificationService notifications)
    {
        _auth = auth;
        _navigation = navigation;
        _dialogs = dialogs;
        _notifications = notifications;
        Title = "Profile";
    }

    [ObservableProperty]
    public partial UserInfo? User { get; set; }

    [ObservableProperty]
    public partial string FullName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PhoneNumber { get; set; }

    [ObservableProperty]
    public partial bool IsEditing { get; set; }

    [ObservableProperty]
    public partial int UnreadNotifications { get; set; }

    public string? Validate()
    {
        var name = FullName.Trim();
        if (name.Length is < 2 or > 100) return "Enter your full name (2 to 100 characters).";
        if (!InputValidator.IsValidPhone(PhoneNumber)) return "Enter a valid phone number.";
        return null;
    }

    [RelayCommand]
    private Task LoadAsync() => RunBusyAsync(async () =>
    {
        var profileTask = _auth.GetProfileAsync();
        var unreadTask = _notifications.GetUnreadCountAsync();
        await Task.WhenAll(profileTask, unreadTask);
        Show(profileTask.Result);
        UnreadNotifications = unreadTask.Result;
    });

    [RelayCommand]
    private void Edit()
    {
        if (User is not null) Show(User);
        IsEditing = true;
        ErrorMessage = null;
        SuccessMessage = null;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        if (User is not null) Show(User);
        IsEditing = false;
        ErrorMessage = null;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = Validate();
        if (HasError) return;

        var phone = string.IsNullOrWhiteSpace(PhoneNumber) ? null : PhoneNumber.Trim();
        var ok = await RunBusyAsync(async () =>
            Show(await _auth.UpdateProfileAsync(new UpdateProfileRequest(FullName.Trim(), phone))));

        if (ok)
        {
            IsEditing = false;
            SuccessMessage = "Profile saved.";
        }
    }

    [RelayCommand]
    private Task OpenNotificationsAsync() => _navigation.GoToAsync(AppRoutes.Notifications);

    [RelayCommand]
    private Task ChangePasswordAsync() => _navigation.GoToAsync(AppRoutes.ChangePassword);

    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (!await _dialogs.ConfirmAsync("Sign out", "Do you want to sign out?", accept: "Sign out", cancel: "Stay"))
            return;

        await _auth.LogoutAsync();
        await _navigation.GoToAsync($"//{AppRoutes.Login}");
    }

    private void Show(UserInfo user)
    {
        User = user;
        FullName = user.FullName;
        PhoneNumber = user.PhoneNumber;
    }
}
