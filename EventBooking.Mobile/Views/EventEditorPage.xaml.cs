using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Views;

public partial class EventEditorPage : ContentPage
{
    public EventEditorPage(EventEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
