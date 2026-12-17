using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>The profile icon at the top right: opens the account menu and follows the user's choice.</summary>
public partial class AccountMenuViewModel(
    IAuthService auth, INavigationService navigation, IDialogService dialogs)
{
    [RelayCommand]
    private async Task OpenAsync()
    {
        if (auth.CurrentUser is not { } user) return;

        switch (await dialogs.ShowAccountMenuAsync(user))
        {
            case AccountMenuChoice.Profile:
                await navigation.GoToAsync(AppRoutes.Profile);
                break;
            case AccountMenuChoice.Settings:
                await navigation.GoToAsync(AppRoutes.Settings);
                break;
            case AccountMenuChoice.SignOut:
                await SignOut.ConfirmAsync(auth, navigation, dialogs);
                break;
        }
    }
}

/// <summary>The bell next to the profile icon. One instance is shared by all pages, so they show the same count.</summary>
public partial class NotificationBellViewModel(
    IAuthService auth, INotificationService notifications, INavigationService navigation) : ObservableObject
{
    [ObservableProperty]
    public partial int UnreadCount { get; set; }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        try
        {
            UnreadCount = auth.IsSignedIn ? await notifications.GetUnreadCountAsync() : 0;
        }
        catch (Exception)
        {
            // Offline or signed out meanwhile: keep the last count; the page shows its own error.
        }
    }

    [RelayCommand]
    private Task OpenAsync() => navigation.GoToAsync(AppRoutes.Notifications);
}

/// <summary>App version and device, shown in Settings.</summary>
public record AppDetails(string AppVersion, string Device, string OperatingSystem);

/// <summary>Settings: password, notifications, app and device details, sign out.</summary>
public partial class SettingsViewModel(
    AppDetails details, IAuthService auth, INavigationService navigation, IDialogService dialogs) : BaseViewModel
{
    public AppDetails Details { get; } = details;

    [RelayCommand]
    private Task ChangePasswordAsync() => navigation.GoToAsync(AppRoutes.ChangePassword);

    [RelayCommand]
    private Task OpenNotificationsAsync() => navigation.GoToAsync(AppRoutes.Notifications);

    [RelayCommand]
    private Task LogoutAsync() => SignOut.ConfirmAsync(auth, navigation, dialogs);
}

internal static class SignOut
{
    /// <summary>Asks first, then ends the session and opens Login.</summary>
    public static async Task ConfirmAsync(IAuthService auth, INavigationService navigation, IDialogService dialogs)
    {
        if (!await dialogs.ConfirmAsync("Sign out", "Do you want to sign out?", accept: "Sign out", cancel: "Stay"))
            return;

        await auth.LogoutAsync();
        await navigation.GoToAsync($"//{AppRoutes.Login}");
    }
}
