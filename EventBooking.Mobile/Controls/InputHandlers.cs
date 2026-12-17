using Microsoft.Maui.Handlers;

namespace EventBooking.Mobile.Controls;

/// <summary>Windows gives date and time boxes their own width; this makes them fill their column like other inputs.</summary>
internal static class InputHandlers
{
    internal static void Configure()
    {
#if WINDOWS
        DatePickerHandler.Mapper.AppendToMapping("FillColumn", (handler, _) =>
            handler.PlatformView.HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch);
        TimePickerHandler.Mapper.AppendToMapping("FillColumn", (handler, _) =>
            handler.PlatformView.HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch);
#endif
    }
}
