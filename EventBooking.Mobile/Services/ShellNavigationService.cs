namespace EventBooking.Mobile.Services;

public sealed class ShellNavigationService : INavigationService
{
    /// <summary>
    /// Pages slide in only on phones. On desktop the sidebar stays beside most pages, and a slide made it
    /// look as if the sidebar moved too: there only the page content beside it changes.
    /// </summary>
    public static bool Animate => DeviceInfo.Idiom == DeviceIdiom.Phone;

    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null) =>
        MainThread.InvokeOnMainThreadAsync(() => parameters is null
            ? Shell.Current.GoToAsync(route, Animate)
            : Shell.Current.GoToAsync(route, Animate, parameters));

    public Task GoBackAsync() => MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync("..", Animate));

    public void RunOnUiThread(Action action) => MainThread.BeginInvokeOnMainThread(action);
}
