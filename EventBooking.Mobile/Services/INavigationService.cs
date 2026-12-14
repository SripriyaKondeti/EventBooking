namespace EventBooking.Mobile.Services;

/// <summary>Lets ViewModels navigate without referencing Shell or pages directly.</summary>
public interface INavigationService
{
    /// <summary>Navigates to a route, optionally passing query parameters to the target ViewModel.</summary>
    Task GoToAsync(string route, IDictionary<string, object>? parameters = null);

    Task GoBackAsync();

    /// <summary>Runs UI work on the main thread (events from background HTTP calls arrive elsewhere).</summary>
    void RunOnUiThread(Action action);
}
