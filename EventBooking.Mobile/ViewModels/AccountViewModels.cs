using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>The account actions in the sidebar of each Home; on phones they open as a menu.</summary>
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
                await ViewDetailsAsync();
                break;
            case AccountMenuChoice.ChangePassword:
                await ChangePasswordAsync();
                break;
            case AccountMenuChoice.SignOut:
                await SignOutAsync();
                break;
        }
    }

    [RelayCommand] private Task ViewDetailsAsync() => navigation.GoToAsync(AppRoutes.Profile);
    [RelayCommand] private Task ChangePasswordAsync() => navigation.GoToAsync(AppRoutes.ChangePassword);
    [RelayCommand] private Task SignOutAsync() => SignOut.ConfirmAsync(auth, navigation, dialogs);
}

/// <summary>The bell at the top right. One instance is shared by all pages, so they show the same count.</summary>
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
