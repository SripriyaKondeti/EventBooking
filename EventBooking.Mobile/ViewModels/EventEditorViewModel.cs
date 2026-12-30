using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Create or edit an event. Receives an optional <see cref="NavParams.EventId"/>; without it the
/// editor creates a new event. Dates are entered in local time and sent to the API as UTC.
/// </summary>
public partial class EventEditorViewModel : BaseViewModel, IQueryAttributable
{
    public const int MaxCapacity = 100_000;

    private readonly IEventService _events;
    private readonly IOrganizerService _organizer;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IFilePickerService? _files;
    private string? _rowVersion;
    private DateTime _startUtc;

    public EventEditorViewModel(
        IEventService events, IOrganizerService organizer, INavigationService navigation, IDialogService dialogs,
        IFilePickerService? files = null)
    {
        _events = events;
        _organizer = organizer;
        _navigation = navigation;
        _dialogs = dialogs;
        _files = files;
        Title = "New Event";
        Errors.Link(StartField, nameof(StartDate), nameof(StartTime));
        Errors.Link(EndField, nameof(EndDate), nameof(EndTime), nameof(StartDate), nameof(StartTime));

        var start = DateTime.Today.AddDays(7);
        StartDate = start;
        StartTime = new TimeSpan(18, 0, 0);
        EndDate = start;
        EndTime = new TimeSpan(21, 0, 0);
    }

    public ObservableCollection<EventCategory> Categories { get; } = [];
    public ObservableCollection<EventLocation> Locations { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditMode))]
    [NotifyCanExecuteChangedFor(nameof(CancelEventCommand))]
    public partial int? EventId { get; set; }

    public bool IsEditMode => EventId.HasValue;

    /// <summary>Seats already booked. When editing, capacity can't go below this.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBookedSeats))]
    public partial int BookedSeats { get; set; }

    public bool HasBookedSeats => BookedSeats > 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelEventCommand), nameof(SaveCommand), nameof(PickBannerCommand))]
    [NotifyPropertyChangedFor(nameof(CanEdit), nameof(ReadOnlyReason))]
    public partial EventStatus Status { get; set; } = EventStatus.Draft;

    /// <summary>Cancelled and started events can't be changed (the API refuses with 409).</summary>
    public bool CanEdit => ReadOnlyReason is null;

    public string? ReadOnlyReason =>
        Status == EventStatus.Cancelled ? "This event is cancelled and can no longer be edited."
        : IsEditMode && _startUtc != default && _startUtc <= DateTime.UtcNow ? "This event has already started and can no longer be edited."
        : null;

    /// <summary>An image picked before the event exists; uploaded right after it is created.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PendingBannerName))]
    [NotifyPropertyChangedFor(nameof(HasBanner))]
    public partial PickedFile? PendingBanner { get; set; }

    /// <summary>True when there is a banner (saved link or picked file) that Remove can clear.</summary>
    public bool HasBanner => !string.IsNullOrWhiteSpace(BannerImageUrl) || PendingBanner is not null;

    public string? PendingBannerName => PendingBanner?.FileName;

    // "EventTitle" because BaseViewModel.Title is the page title.
    [ObservableProperty]
    public partial string EventTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Description { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBanner))]
    public partial string? BannerImageUrl { get; set; }

    [ObservableProperty]
    public partial EventCategory? SelectedCategory { get; set; }

    [ObservableProperty]
    public partial EventLocation? SelectedLocation { get; set; }

    [ObservableProperty]
    public partial DateTime StartDate { get; set; }

    [ObservableProperty]
    public partial TimeSpan StartTime { get; set; }

    [ObservableProperty]
    public partial DateTime EndDate { get; set; }

    [ObservableProperty]
    public partial TimeSpan EndTime { get; set; }

    [ObservableProperty]
    public partial int Capacity { get; set; } = 100;

    /// <summary>What is typed in the Capacity box; <see cref="Capacity"/> follows it while it is a whole number.</summary>
    [ObservableProperty]
    public partial string CapacityText { get; set; } = "100";

    /// <summary>What is typed in the Fee box; <see cref="Fee"/> follows it while it is a number.</summary>
    [ObservableProperty]
    public partial string FeeText { get; set; } = "0";

    partial void OnCapacityTextChanged(string value)
    {
        if (int.TryParse(value?.Trim(), out var seats)) Capacity = seats;
    }

    partial void OnCapacityChanged(int value)
    {
        if (!int.TryParse(CapacityText?.Trim(), out var seats) || seats != value) CapacityText = value.ToString();
    }

    partial void OnFeeTextChanged(string value)
    {
        if (TryParseFee(value, out var fee)) Fee = fee;
    }

    partial void OnFeeChanged(decimal value)
    {
        if (!TryParseFee(FeeText, out var fee) || fee != value) FeeText = value.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);
    }

    private static bool TryParseFee(string? text, out decimal fee) =>
        decimal.TryParse(text?.Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out fee);

    [ObservableProperty]
    public partial decimal Fee { get; set; }

    /// <summary>False keeps the event as a Draft that users can't see.</summary>
    [ObservableProperty]
    public partial bool Publish { get; set; } = true;

    public DateTime StartUtc => ToUtc(StartDate, StartTime);
    public DateTime EndUtc => ToUtc(EndDate, EndTime);

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        EventId = query.TryGetValue(NavParams.EventId, out var id) ? Convert.ToInt32(id) : null;
        Title = IsEditMode ? "Edit Event" : "New Event";
        LoadCommand.Execute(null);
    }

    /// <summary>Returns the first validation error, or null when the form is valid.</summary>
    /// <summary>Keys of the messages under the date and time boxes: each clears when its date or time changes.</summary>
    public const string StartField = "Start", EndField = "End";

    /// <summary>The bar's message when Save found fields to fix (the page then scrolls to the first).</summary>
    public const string FixFieldsMessage = "Please fix the fields marked in red.";

    /// <summary>Shows a message under each field that needs one (in the form's order); returns the first, or null when the form is valid.</summary>
    public string? Validate(DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        var title = EventTitle.Trim();
        var description = Description.Trim();
        var capacityTyped = int.TryParse(CapacityText?.Trim(), out _);
        var feeTyped = TryParseFee(FeeText, out _);

        Errors.Set(nameof(EventTitle), title.Length == 0 ? "Title is required."
            : title.Length is < 3 or > 200 ? "Enter 3 to 200 characters." : null);
        Errors.Set(nameof(Description), description.Length == 0 ? "Description is required."
            : description.Length is < 10 or > 4000 ? "Enter 10 to 4000 characters." : null);
        Errors.Set(nameof(SelectedCategory), SelectedCategory is null ? "Choose a category." : null);
        Errors.Set(nameof(SelectedLocation), SelectedLocation is null ? "Choose a venue." : null);
        Errors.Set(StartField, StartUtc <= now ? "The event must start in the future." : null);
        Errors.Set(EndField, EndUtc <= StartUtc ? "End date and time must be after the start." : null);
        Errors.Set(nameof(CapacityText), string.IsNullOrWhiteSpace(CapacityText) ? "Capacity is required."
            : !capacityTyped ? "Enter a whole number of seats."
            : Capacity is < 1 or > MaxCapacity ? $"Capacity must be between 1 and {MaxCapacity:N0}."
            : IsEditMode && Capacity < BookedSeats ? $"Capacity can't be lower than the {Plural.Of(BookedSeats, "seat")} already booked." : null);
        Errors.Set(nameof(FeeText), string.IsNullOrWhiteSpace(FeeText) ? "Fee is required (enter 0 for a free event)."
            : !feeTyped ? "Enter an amount, for example 499." : Fee < 0 ? "Fee can't be negative." : null);
        Errors.Set(nameof(BannerImageUrl), !string.IsNullOrWhiteSpace(BannerImageUrl) && !InputValidator.IsValidHttpUrl(BannerImageUrl)
            ? "Banner image must be a valid http(s) URL." : null);
        return Errors.First;
    }

    [RelayCommand]
    private Task LoadAsync() => RunBusyAsync(async () =>
    {
        if (Categories.Count == 0)
        {
            var categoriesTask = _events.GetCategoriesAsync();
            var locationsTask = _events.GetLocationsAsync();
            await Task.WhenAll(categoriesTask, locationsTask);

            foreach (var c in categoriesTask.Result) Categories.Add(c);
            foreach (var l in locationsTask.Result.OrderBy(l => l.City).ThenBy(l => l.VenueName)) Locations.Add(l);
        }

        if (EventId is int id)
        {
            Populate(await _events.GetEventAsync(id));
        }
    });

    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SaveAsync()
    {
        // The form is long: the bar at the bottom says why nothing was saved, the fields say what to fix.
        ErrorMessage = null; // so a second Save with mistakes scrolls to them again
        if (Validate() is not null)
        {
            ErrorMessage = FixFieldsMessage;
            return;
        }

        var banner = string.IsNullOrWhiteSpace(BannerImageUrl) ? null : BannerImageUrl.Trim();

        var ok = await RunBusyAsync(async () =>
        {
            var saved = EventId is int id
                ? await _organizer.UpdateEventAsync(id, new UpdateEventRequest(
                    EventTitle.Trim(), Description.Trim(), banner,
                    SelectedCategory!.CategoryId, SelectedLocation!.LocationId,
                    StartUtc, EndUtc, Capacity, Fee, Publish, _rowVersion!))
                : await _organizer.CreateEventAsync(new CreateEventRequest(
                    EventTitle.Trim(), Description.Trim(), banner,
                    SelectedCategory!.CategoryId, SelectedLocation!.LocationId,
                    StartUtc, EndUtc, Capacity, Fee, Publish));
            Populate(saved);

            // A picture chosen while creating: upload it now that the event has an id.
            if (PendingBanner is { } file)
            {
                await using var stream = await file.OpenReadAsync();
                Populate(await _organizer.UploadBannerAsync(saved.EventId, stream, file.FileName, file.ContentType));
                PendingBanner = null;
            }
        });

        if (ok)
        {
            await _dialogs.ShowAlertAsync("Saved", Publish ? "Your event is published." : "Your event was saved as a draft.");
            await _navigation.GoBackAsync();
        }
    }

    /// <summary>
    /// Picks a JPEG/PNG/WebP banner (max 2 MB). For an existing event it is uploaded straight away;
    /// for a new one it is uploaded after the first save.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task PickBannerAsync()
    {
        if (_files is null) return;

        PickedFile? file;
        try
        {
            file = await _files.PickImageAsync();
        }
        catch (Exception ex) when (ex is PermissionException or NotSupportedException)
        {
            ErrorMessage = "The app isn't allowed to open files on this device.";
            return;
        }
        if (file is null) return;

        if (EventId is not int id)
        {
            PendingBanner = file;
            return;
        }

        var ok = await RunBusyAsync(async () =>
        {
            await using var stream = await file.OpenReadAsync();
            Populate(await _organizer.UploadBannerAsync(id, stream, file.FileName, file.ContentType));
        });
        if (ok) SuccessMessage = "Banner image updated.";
    }

    [RelayCommand]
    private void RemoveBanner()
    {
        BannerImageUrl = null;
        PendingBanner = null;
    }

    private bool CanCancelEvent() => IsEditMode && Status != EventStatus.Cancelled;

    [RelayCommand(CanExecute = nameof(CanCancelEvent))]
    private async Task CancelEventAsync()
    {
        var reason = await _dialogs.PromptAsync(
            "Cancel Event", "Tell attendees why the event is cancelled (at least 5 characters).",
            accept: "Cancel Event", cancel: "Back");
        if (reason is null) return;

        if (reason.Trim().Length < 5)
        {
            ErrorMessage = "Enter a cancellation reason of at least 5 characters.";
            return;
        }

        var ok = await RunBusyAsync(() =>
            _organizer.CancelEventAsync(EventId!.Value, new CancelEventRequest(reason.Trim())));

        if (ok)
        {
            Status = EventStatus.Cancelled;
            await _dialogs.ShowAlertAsync("Event Cancelled", "Attendees will be notified.");
            await _navigation.GoBackAsync();
        }
    }

    private void Populate(EventDetails e)
    {
        EventId = e.EventId;
        _rowVersion = e.RowVersion;
        _startUtc = DateTime.SpecifyKind(e.StartDateTime, DateTimeKind.Utc);
        Status = e.Status;
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(ReadOnlyReason));
        SaveCommand.NotifyCanExecuteChanged();
        PickBannerCommand.NotifyCanExecuteChanged();
        BookedSeats = e.BookedSeats;
        EventTitle = e.Title;
        Description = e.Description;
        BannerImageUrl = e.BannerImageUrl;
        SelectedCategory = Categories.FirstOrDefault(c => c.CategoryId == e.Category.CategoryId);
        SelectedLocation = Locations.FirstOrDefault(l => l.LocationId == e.Location.LocationId);

        var start = DateTime.SpecifyKind(e.StartDateTime, DateTimeKind.Utc).ToLocalTime();
        var end = DateTime.SpecifyKind(e.EndDateTime, DateTimeKind.Utc).ToLocalTime();
        StartDate = start.Date;
        StartTime = start.TimeOfDay;
        EndDate = end.Date;
        EndTime = end.TimeOfDay;

        Capacity = e.Capacity;
        Fee = e.Fee;
        Publish = e.Status == EventStatus.Published;
    }

    private static DateTime ToUtc(DateTime date, TimeSpan time) =>
        DateTime.SpecifyKind(date.Date + time, DateTimeKind.Local).ToUniversalTime();
}
