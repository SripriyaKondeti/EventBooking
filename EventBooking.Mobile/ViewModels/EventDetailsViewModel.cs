using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Receives <see cref="NavParams.EventId"/>.</summary>
public partial class EventDetailsViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IEventService _events;
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public EventDetailsViewModel(IEventService events, IAuthService auth, INavigationService navigation)
    {
        _events = events;
        _auth = auth;
        _navigation = navigation;
        Title = "Event details";
    }

    [ObservableProperty]
    public partial int EventId { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BookNowCommand))]
    public partial EventDetails? Event { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.EventId, out var id))
        {
            EventId = Convert.ToInt32(id);
            LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private Task LoadAsync() => RunBusyAsync(async () =>
    {
        Event = await _events.GetEventAsync(EventId);
        Title = Event.Title;
    });

    // The backend still decides; this only hides the button for events that can't be booked.
    private bool CanBook() => Event?.IsBookable == true;

    [RelayCommand(CanExecute = nameof(CanBook))]
    private Task BookNowAsync()
    {
        if (!_auth.IsSignedIn) return _navigation.GoToAsync(AppRoutes.Login);

        return _navigation.GoToAsync(AppRoutes.Booking,
            new Dictionary<string, object> { [NavParams.Event] = Event! });
    }
}
