using System.Windows.Input;
using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Models;

namespace EventBooking.Mobile.Controls;

/// <summary>Reusable event row. Set <see cref="Event"/> and optionally <see cref="TapCommand"/> (receives the event).</summary>
public partial class EventCard : ContentView
{
    public static readonly BindableProperty EventProperty = BindableProperty.Create(
        nameof(Event), typeof(EventSummary), typeof(EventCard), propertyChanged: (b, _, n) => ((EventCard)b).Show(n as EventSummary));

    public static readonly BindableProperty TapCommandProperty = BindableProperty.Create(
        nameof(TapCommand), typeof(ICommand), typeof(EventCard));

    public EventCard()
    {
        InitializeComponent();
    }

    public EventSummary? Event
    {
        get => (EventSummary?)GetValue(EventProperty);
        set => SetValue(EventProperty, value);
    }

    public ICommand? TapCommand
    {
        get => (ICommand?)GetValue(TapCommandProperty);
        set => SetValue(TapCommandProperty, value);
    }

    // Display only: seat text and the status chip.
    private void Show(EventSummary? e)
    {
        Card.BindingContext = e;
        if (e is null) return;

        SeatsLabel.Text = e.IsSoldOut ? "Sold out" : $"{e.AvailableSeats}/{e.Capacity} seats left";
        SeatsLabel.TextColor = e.IsSoldOut ? StatusColorConverter.Red : StatusColorConverter.Green;

        var (text, color) = e switch
        {
            { Status: EventStatus.Cancelled } => ("Cancelled", StatusColorConverter.Red),
            { Status: EventStatus.Draft } => ("Draft", StatusColorConverter.Amber),
            { IsCompleted: true } => ("Ended", StatusColorConverter.Grey),
            { IsFeatured: true } => ("Featured", StatusColorConverter.Purple),
            _ => ((string?)null, StatusColorConverter.Grey),
        };
        StatusChip.IsVisible = text is not null;
        StatusText.Text = text;
        StatusChip.BackgroundColor = StatusColorConverter.Soft(color);
        StatusText.TextColor = StatusColorConverter.OnSoft(color);
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (TapCommand?.CanExecute(Event) == true) TapCommand.Execute(Event);
    }
}
