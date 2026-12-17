using Microsoft.Maui.Handlers;

namespace EventBooking.Mobile.Controls;

/// <summary>A full-width menu row: a real button (keyboard and screen reader friendly) with left-aligned content.</summary>
public class MenuButton : Button
{
    /// <summary>MAUI has no text alignment for buttons, so it is set on the native control.</summary>
    internal static void ConfigureHandler() =>
        ButtonHandler.Mapper.AppendToMapping(nameof(MenuButton), (handler, button) =>
        {
            if (button is not MenuButton) return;
#if WINDOWS
            handler.PlatformView.HorizontalContentAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Left;
#elif ANDROID
            handler.PlatformView.Gravity = Android.Views.GravityFlags.Start | Android.Views.GravityFlags.CenterVertical;
#elif IOS || MACCATALYST
            handler.PlatformView.HorizontalAlignment = UIKit.UIControlContentHorizontalAlignment.Leading;
#endif
        });
}
