using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>When an event starts, for the Explore date filter.</summary>
public enum DateRangeOption
{
    AnyDate,
    Today,
    ThisWeekend,
    Next7Days,
    Next30Days,
    CustomDates,
}

/// <summary>
/// Event list with keyword search, category / city / venue / date filters, sorting by date,
/// popularity or fee, and "load more" paging. Receives an optional <see cref="NavParams.CategoryId"/>
/// from the Home category shortcuts.
/// </summary>
public partial class ExploreViewModel : BaseViewModel, IQueryAttributable
{
    public const int PageSize = 6;

    private readonly IEventService _events;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _time;
    private IReadOnlyList<EventLocation> _allLocations = [];
    private int? _pendingCategoryId;
    private bool _lookupsLoaded;
    private int _page;

    public ExploreViewModel(IEventService events, INavigationService navigation, TimeProvider? time = null)
    {
        _events = events;
        _navigation = navigation;
        _time = time ?? TimeProvider.System;
        Title = "Explore";
        var today = _time.GetLocalNow().Date;
        CustomFrom = today;
        CustomTo = today.AddDays(30);

        // Each list starts with an "Any ..." entry, so one filter can be reset without clearing the rest.
        Categories.Add(AnyCategory);
        Cities.Add(AnyCity);
        Venues.Add(AnyVenue);
        SelectedCategory = AnyCategory;
        SelectedCity = AnyCity;
        SelectedVenue = AnyVenue;
    }

    /// <summary>First entry of each filter list: no filter.</summary>
    public static readonly EventCategory AnyCategory = new(0, "Any category", null, null);
    public const string AnyCity = "Any city";
    public static readonly EventLocation AnyVenue = new(0, string.Empty, "Any venue", string.Empty, null);

    private static bool IsAny(string? city) => string.IsNullOrEmpty(city) || city == AnyCity;

    public ObservableCollection<EventSummary> Events { get; } = [];
    public ObservableCollection<EventCategory> Categories { get; } = [];
    public ObservableCollection<string> Cities { get; } = [];

    /// <summary>Venues in the selected city (all venues when no city is chosen).</summary>
    public ObservableCollection<EventLocation> Venues { get; } = [];

    public IReadOnlyList<EventSortBy> SortOptions { get; } = Enum.GetValues<EventSortBy>();
    public IReadOnlyList<DateRangeOption> DateOptions { get; } = Enum.GetValues<DateRangeOption>();

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial EventCategory? SelectedCategory { get; set; }

    [ObservableProperty]
    public partial string? SelectedCity { get; set; }

    [ObservableProperty]
    public partial EventLocation? SelectedVenue { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustomDate))]
    public partial DateRangeOption DateRange { get; set; } = DateRangeOption.AnyDate;

    public bool IsCustomDate => DateRange == DateRangeOption.CustomDates;

    [ObservableProperty]
    public partial DateTime CustomFrom { get; set; }

    [ObservableProperty]
    public partial DateTime CustomTo { get; set; }

    [ObservableProperty]
    public partial EventSortBy SortBy { get; set; } = EventSortBy.StartDate;

    [ObservableProperty]
    public partial bool FreeOnly { get; set; }

    /// <summary>Show or hide the filter panel.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilterToggleLabel))]
    public partial bool ShowFilters { get; set; }

    public string FilterToggleLabel => ShowFilters ? "Less filters" : "More filters";

    /// <summary>Bound to RefreshView.IsRefreshing.</summary>
    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool HasMore { get; set; }

    [ObservableProperty]
    public partial int TotalCount { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.CategoryId, out var id))
        {
            _pendingCategoryId = Convert.ToInt32(id);
            query.Clear();
            if (_lookupsLoaded)
            {
                SelectCategory(_pendingCategoryId.Value);
                SearchCommand.Execute(null);
            }
        }
    }

    partial void OnSelectedCityChanged(string? value)
    {
        var keep = SelectedVenue;
        Venues.Clear();
        Venues.Add(AnyVenue);
        foreach (var l in _allLocations.Where(l => IsAny(value) || l.City == value).OrderBy(l => l.VenueName))
            Venues.Add(l);
        // Clearing the list makes the picker drop its selection; keep the venue if it is still listed.
        SelectedVenue = keep is not null && Venues.Contains(keep) ? keep : AnyVenue;
    }

    /// <summary>Loads lookups (first time only) and the first page of events.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            if (!_lookupsLoaded) await LoadLookupsAsync();
            if (_pendingCategoryId is int categoryId) SelectCategory(categoryId);
            await LoadPageAsync(1);
        });
        IsRefreshing = false;
    }

    /// <summary>Re-runs the search from page 1 with the current filters.</summary>
    [RelayCommand]
    private async Task SearchAsync()
    {
        var error = ValidateFilters();
        if (error is not null)
        {
            ErrorMessage = error;
            return;
        }
        await RunBusyAsync(() => LoadPageAsync(1));
    }

    public int CurrentPage => Math.Max(1, _page);
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public string PageLabel => $"Page {CurrentPage} of {TotalPages}";
    public bool CanGoPrevious => _page > 1;
    public bool CanGoNext => HasMore;

    [RelayCommand]
    private Task PreviousPageAsync() => _page > 1
        ? RunBusyAsync(() => LoadPageAsync(_page - 1))
        : Task.CompletedTask;

    [RelayCommand]
    private Task NextPageAsync() => HasMore
        ? RunBusyAsync(() => LoadPageAsync(_page + 1))
        : Task.CompletedTask;

    [RelayCommand]
    private void ToggleFilters() => ShowFilters = !ShowFilters;

    [RelayCommand]
    private Task ClearFiltersAsync()
    {
        SearchText = null;
        SelectedCategory = AnyCategory;
        SelectedCity = AnyCity;
        SelectedVenue = AnyVenue;
        DateRange = DateRangeOption.AnyDate;
        FreeOnly = false;
        SortBy = EventSortBy.StartDate;
        return SearchAsync();
    }

    [RelayCommand]
    private Task OpenEventAsync(EventSummary? item) =>
        item is null
            ? Task.CompletedTask
            : _navigation.GoToAsync(AppRoutes.EventDetails,
                new Dictionary<string, object> { [NavParams.EventId] = item.EventId });

    public string? ValidateFilters() =>
        IsCustomDate && CustomTo.Date < CustomFrom.Date ? "The 'to' date must be on or after the 'from' date." : null;

    /// <summary>The selected date option as a UTC range (local days, converted).</summary>
    public (DateTime? From, DateTime? To) ResolveDateRange()
    {
        var now = _time.GetLocalNow();
        var today = now.Date;
        (DateTime? from, DateTime? to) local = DateRange switch
        {
            DateRangeOption.Today => (today, today.AddDays(1).AddTicks(-1)),
            DateRangeOption.ThisWeekend => Weekend(today),
            DateRangeOption.Next7Days => (today, today.AddDays(8).AddTicks(-1)),
            DateRangeOption.Next30Days => (today, today.AddDays(31).AddTicks(-1)),
            DateRangeOption.CustomDates => (CustomFrom.Date, CustomTo.Date.AddDays(1).AddTicks(-1)),
            _ => (null, null),
        };
        return (ToUtc(local.from, now.Offset), ToUtc(local.to, now.Offset));

        static (DateTime?, DateTime?) Weekend(DateTime today)
        {
            // Saturday and Sunday of this week (today if it's already the weekend).
            var daysToSaturday = ((int)DayOfWeek.Saturday - (int)today.DayOfWeek + 7) % 7;
            var saturday = today.DayOfWeek == DayOfWeek.Sunday ? today.AddDays(-1) : today.AddDays(daysToSaturday);
            var start = saturday < today ? today : saturday;
            return (start, saturday.AddDays(2).AddTicks(-1));
        }

        static DateTime? ToUtc(DateTime? local, TimeSpan offset) =>
            local is null ? null : DateTime.SpecifyKind(local.Value - offset, DateTimeKind.Utc);
    }

    public EventQuery BuildQuery(int page)
    {
        var (from, to) = ResolveDateRange();
        var venue = SelectedVenue is { LocationId: > 0 } v ? v : null;
        return new EventQuery
        {
            Keyword = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
            CategoryId = SelectedCategory is { CategoryId: > 0 } category ? category.CategoryId : null,
            City = venue is null && !IsAny(SelectedCity) ? SelectedCity : null,
            LocationId = venue?.LocationId,
            From = from,
            To = to,
            FreeOnly = FreeOnly,
            SortBy = SortBy,
            // Most popular / most expensive first; soonest first for dates.
            Descending = SortBy != EventSortBy.StartDate,
            Page = page,
            PageSize = PageSize,
        };
    }

    private void SelectCategory(int categoryId)
    {
        SelectedCategory = Categories.FirstOrDefault(c => c.CategoryId == categoryId) ?? AnyCategory;
        _pendingCategoryId = null;
    }

    private async Task LoadLookupsAsync()
    {
        var categoriesTask = _events.GetCategoriesAsync();
        var locationsTask = _events.GetLocationsAsync();
        await Task.WhenAll(categoriesTask, locationsTask);

        var category = SelectedCategory;
        Categories.Clear();
        Categories.Add(AnyCategory);
        foreach (var c in categoriesTask.Result) Categories.Add(c);
        SelectedCategory = Categories.FirstOrDefault(c => c.CategoryId == category?.CategoryId) ?? AnyCategory;

        _allLocations = locationsTask.Result;
        var city = SelectedCity;
        Cities.Clear();
        Cities.Add(AnyCity);
        foreach (var name in _allLocations.Select(l => l.City).Distinct().Order()) Cities.Add(name);
        SelectedCity = city is not null && Cities.Contains(city) ? city : AnyCity;
        OnSelectedCityChanged(SelectedCity);
        _lookupsLoaded = true;
    }

    private async Task LoadPageAsync(int page)
    {
        var result = await _events.GetEventsAsync(BuildQuery(page));

        Events.SyncWith(result.Items);

        _page = page;
        HasMore = result.HasNextPage;
        TotalCount = result.TotalCount;
        IsEmpty = Events.Count == 0;
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }
}
