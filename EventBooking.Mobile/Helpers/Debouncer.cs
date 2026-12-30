namespace EventBooking.Mobile.Helpers;

/// <summary>
/// Runs an action once typing pauses: each call restarts the wait, so only the last one runs.
/// Used for search-as-you-type on screens that search on the server (Explore, Admin Events).
/// </summary>
public sealed class Debouncer(TimeSpan delay)
{
    private CancellationTokenSource? _pending;

    /// <summary>Default pause before a search runs.</summary>
    public static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(400);

    /// <summary>
    /// Waits for the pause, then for <paramref name="isBusy"/> to clear (a load already running would
    /// otherwise skip this one and leave stale results), then runs the action.
    /// </summary>
    public async void Run(Func<Task> action, Func<bool> isBusy)
    {
        _pending?.Cancel();
        var cts = _pending = new CancellationTokenSource();
        try
        {
            await Task.Delay(delay, cts.Token);
            while (isBusy())
                await Task.Delay(50, cts.Token);
            await action();
        }
        catch (OperationCanceledException)
        {
            // A newer keystroke replaced this search.
        }
    }

    /// <summary>Drops a search that is still waiting, e.g. when filters are cleared and searched at once.</summary>
    public void Cancel() => _pending?.Cancel();
}
