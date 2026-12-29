using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Page number, labels and Previous / Next for a table. Bound by Controls/PagerBar.</summary>
public abstract partial class Pager(string noun) : ObservableObject
{
    /// <summary>Rows per page; the same as the admin tables.</summary>
    public const int PageSize = 7;

    public int CurrentPage { get; private set; } = 1;
    public abstract int TotalCount { get; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public string PageLabel => $"Page {CurrentPage} of {TotalPages}";
    public string ResultsSummary => Helpers.Plural.Of(TotalCount, noun);
    public bool CanGoPrevious => CurrentPage > 1;
    public bool CanGoNext => CurrentPage < TotalPages;

    [RelayCommand] private void PreviousPage() => GoTo(CurrentPage - 1);
    [RelayCommand] private void NextPage() => GoTo(CurrentPage + 1);

    /// <summary>Shows a page; numbers outside the list go to the nearest page.</summary>
    protected void GoTo(int page)
    {
        CurrentPage = Math.Clamp(page, 1, TotalPages);
        ShowPage();
        OnPropertyChanged(string.Empty); // every label and button state
    }

    protected abstract void ShowPage();
}

/// <summary>A list that is already loaded, shown one page at a time.</summary>
public sealed class PagedList<T>(string noun) : Pager(noun)
{
    private IReadOnlyList<T> _all = [];

    /// <summary>The rows of the current page.</summary>
    public ObservableCollection<T> Items { get; } = [];

    public override int TotalCount => _all.Count;

    /// <summary>Replaces the list. Keep the page after a reload; start at page 1 when a filter changes.</summary>
    public void SetSource(IEnumerable<T> items, bool keepPage)
    {
        _all = items.ToList();
        GoTo(keepPage ? CurrentPage : 1);
    }

    protected override void ShowPage()
    {
        Items.Clear();
        foreach (var item in _all.Skip((CurrentPage - 1) * PageSize).Take(PageSize)) Items.Add(item);
    }
}
