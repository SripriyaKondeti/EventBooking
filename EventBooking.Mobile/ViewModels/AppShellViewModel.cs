using CommunityToolkit.Mvvm.ComponentModel;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Decides which tabs the signed-in user sees and sends the
/// user to the login page at start-up when there is no session, or when the session expires.
/// The API enforces the same roles; hiding tabs is only for convenience.
/// </summary>
public partial class AppShellViewModel : ObservableObject
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public AppShellViewModel(IAuthService auth, INavigationService navigation)
    {
        _auth = auth;
        _navigation = navigation;
        _auth.SessionChanged += (_, _) => _navigation.RunOnUiThread(Refresh);
        _auth.SessionExpired += (_, _) => _navigation.RunOnUiThread(async () =>
            await _navigation.GoToAsync($"//{AppRoutes.Login}",
                new Dictionary<string, object> { [NavParams.Message] = Services.Api.ApiException.SessionExpiredMessage }));
        Refresh();
    }

    [ObservableProperty]
    public partial bool IsSignedIn { get; set; }

    [ObservableProperty]
    public partial bool IsOrganizer { get; set; }

    [ObservableProperty]
    public partial bool IsAdmin { get; set; }

    /// <summary>A User (attendee) account: Home, Explore and My bookings. Organizers and admins don't book.</summary>
    [ObservableProperty]
    public partial bool IsAttendee { get; set; }

    /// <summary>An Organizer account (not admin): the organizer dashboard is their Home.</summary>
    [ObservableProperty]
    public partial bool IsOrganizerRole { get; set; }

    /// <summary>The Home of the signed-in role; Back on the other main pages goes there.</summary>
    public string HomeRoute => AppRoutes.HomeFor(_auth.CurrentUser?.Role);

    /// <summary>Restores the saved session and opens Home, or Login when there is none.</summary>
    public async Task StartAsync()
    {
        var signedIn = false;
        try
        {
            signedIn = await _auth.RestoreSessionAsync();
        }
        catch (Exception)
        {
            // A broken saved session must never stop the app from starting.
        }

        Refresh();
        await _navigation.GoToAsync(signedIn ? HomeRoute : $"//{AppRoutes.Login}");
    }

    private void Refresh()
    {
        var user = _auth.CurrentUser;
        IsSignedIn = user is not null;
        IsOrganizer = user?.IsOrganizer == true;
        IsAdmin = user?.IsAdmin == true;
        IsAttendee = user is null or { Role: UserRole.User };
        IsOrganizerRole = user?.Role == UserRole.Organizer;
    }
}
