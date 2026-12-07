using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Event list with keyword search, category/city filters, sorting and "load more" paging.</summary>
public partial class ExploreViewModel : BaseViewModel
{
    public const int PageSize = 20;

    private readonly IEventService _events;
    private readonly INavigationService _navigation;
    private int _page;

    public ExploreViewModel(IEventService events, INavigationService navigation)
    {
        _events = events;
        _navigation = navigation;
        Title = "Explore";
    }

    public ObservableCollection<EventSummary> Events { get; } = [];
    public ObservableCollection<EventCategory> Categories { get; } = [];
    public ObservableCollection<string> Cities { get; } = [];
    public IReadOnlyList<EventSortBy> SortOptions { get; } = Enum.GetValues<EventSortBy>();

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial EventCategory? SelectedCategory { get; set; }

    [ObservableProperty]
    public partial string? SelectedCity { get; set; }

    [ObservableProperty]
    public partial EventSortBy SortBy { get; set; } = EventSortBy.StartDate;

    [ObservableProperty]
    public partial bool FreeOnly { get; set; }

    /// <summary>Bound to RefreshView.IsRefreshing.</summary>
    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadMoreCommand))]
    public partial bool HasMore { get; set; }

    /// <summary>Loads lookups (first time only) and the first page of events.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(async () =>
        {
            if (Categories.Count == 0) await LoadLookupsAsync();
            await LoadPageAsync(1);
        });
        IsRefreshing = false;
    }

    /// <summary>Re-runs the search from page 1 with the current filters.</summary>
    [RelayCommand]
    private Task SearchAsync() => RunBusyAsync(() => LoadPageAsync(1));

    [RelayCommand(CanExecute = nameof(HasMore))]
    private Task LoadMoreAsync() => RunBusyAsync(() => LoadPageAsync(_page + 1));

    [RelayCommand]
    private Task ClearFiltersAsync()
    {
        SearchText = null;
        SelectedCategory = null;
        SelectedCity = null;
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

    public EventQuery BuildQuery(int page) => new()
    {
        Keyword = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
        CategoryId = SelectedCategory?.CategoryId,
        City = SelectedCity,
        FreeOnly = FreeOnly,
        SortBy = SortBy,
        // Most popular / most expensive first; soonest first for dates.
        Descending = SortBy != EventSortBy.StartDate,
        Page = page,
        PageSize = PageSize,
    };

    private async Task LoadLookupsAsync()
    {
        var categoriesTask = _events.GetCategoriesAsync();
        var locationsTask = _events.GetLocationsAsync();
        await Task.WhenAll(categoriesTask, locationsTask);

        Categories.Clear();
        foreach (var c in categoriesTask.Result) Categories.Add(c);

        Cities.Clear();
        foreach (var city in locationsTask.Result.Select(l => l.City).Distinct().Order()) Cities.Add(city);
    }

    private async Task LoadPageAsync(int page)
    {
        var result = await _events.GetEventsAsync(BuildQuery(page));

        if (page == 1) Events.Clear();
        foreach (var e in result.Items) Events.Add(e);

        _page = page;
        HasMore = result.HasNextPage;
        IsEmpty = Events.Count == 0;
    }
}
