using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// A pop-up shown over the current page: dimmed background, closes on an outside tap, Back or Esc.
/// <see cref="ShowAsync"/> returns the chosen value after the pop-up is gone, or null when it was dismissed.
/// </summary>
public abstract class OverlayPage : ContentPage
{
    private readonly TaskCompletionSource<string?> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _closing;

    protected OverlayPage()
    {
        BackgroundColor = Colors.Transparent;
        // iOS: keep the page underneath visible.
        On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.OverFullScreen);
    }

    /// <summary>
    /// True while a pop-up closes. The page underneath "appears" again at that moment;
    /// pages check this so they don't reload just because a menu was closed.
    /// </summary>
    public static bool IsClosing { get; private set; }

    public async Task<string?> ShowAsync()
    {
        await Shell.Current.Navigation.PushModalAsync(this, animated: false);
        return await _result.Task;
    }

    /// <summary>Puts the card on a dimmed background that closes the pop-up when tapped.</summary>
    protected void SetCard(View card)
    {
        var scrim = new BoxView { Color = Color.FromArgb("#520F172A"), BackgroundColor = Colors.Transparent };
        SemanticProperties.SetDescription(scrim, "Close");
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await CloseAsync(null);
        scrim.GestureRecognizers.Add(tap);
        Content = new Grid { Children = { scrim, card } };
    }

    protected async Task CloseAsync(string? result)
    {
        if (_closing) return;
        _closing = true;
        IsClosing = true;
        try
        {
            await Navigation.PopModalAsync(animated: false);
        }
        finally
        {
            IsClosing = false;
            _result.TrySetResult(result);
        }
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(null);
        return true;
    }

#if WINDOWS
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement view) return;
        var escape = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = global::Windows.System.VirtualKey.Escape };
        escape.Invoked += async (_, e) =>
        {
            e.Handled = true;
            await CloseAsync(null);
        };
        view.KeyboardAcceleratorPlacementMode = Microsoft.UI.Xaml.Input.KeyboardAcceleratorPlacementMode.Hidden;
        view.KeyboardAccelerators.Add(escape);
    }
#endif
}
