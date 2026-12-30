using EventBooking.Mobile.Controls;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class EventEditorPage : ContentPage
{
    public EventEditorPage(EventEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;

        // The form is longer than the window: after a Save with mistakes, show the first field marked in red.
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(viewModel.ErrorMessage) && viewModel.ErrorMessage == EventEditorViewModel.FixFieldsMessage)
                Dispatcher.Dispatch(async () =>
                {
                    if (FormScroll.GetVisualTreeDescendants().OfType<FieldError>().FirstOrDefault(f => f.IsVisible) is { } first)
                        await FormScroll.ScrollToAsync(first, ScrollToPosition.Center, animated: true);
                });
        };
    }
}
