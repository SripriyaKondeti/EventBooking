using System.Windows.Input;

namespace EventBooking.Mobile.Controls;

/// <summary>Date, title and booked seats of an event. <see cref="TapCommand"/> receives the event.</summary>
public partial class BookedEventCard : ContentView
{
    public static readonly BindableProperty TapCommandProperty = BindableProperty.Create(
        nameof(TapCommand), typeof(ICommand), typeof(BookedEventCard));

    public BookedEventCard() => InitializeComponent();

    public ICommand? TapCommand
    {
        get => (ICommand?)GetValue(TapCommandProperty);
        set => SetValue(TapCommandProperty, value);
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (TapCommand?.CanExecute(BindingContext) == true) TapCommand.Execute(BindingContext);
    }
}
