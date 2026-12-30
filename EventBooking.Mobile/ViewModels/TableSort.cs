using CommunityToolkit.Mvvm.ComponentModel;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Sort state of a table, toggled by double-clicking a column header (Controls/SortHeader).
/// The first double-click on a column sorts it ascending, the next one descending, and so on.
/// With no column chosen, the table keeps its own default order.
/// </summary>
public sealed partial class TableSort(Action onChanged) : ObservableObject
{
    /// <summary>The sorted column's key, or null for the table's default order.</summary>
    [ObservableProperty]
    public partial string? Key { get; private set; }

    [ObservableProperty]
    public partial bool Descending { get; private set; }

    /// <summary>Sorts by the column, or flips the direction when it is already the sorted column.</summary>
    public void Toggle(string key)
    {
        if (Key == key)
        {
            Descending = !Descending;
        }
        else
        {
            Key = key;
            Descending = false;
        }
        onChanged();
    }

    /// <summary>"▲" or "▼" for the sorted column, otherwise empty.</summary>
    public string Arrow(string key) => Key != key ? string.Empty : Descending ? "▼" : "▲";

    /// <summary>
    /// Orders the rows by the chosen column. Text compares without case; empty values go last either way.
    /// Unknown or no column: the rows come back in their original order.
    /// </summary>
    public IEnumerable<T> Apply<T>(IEnumerable<T> rows, IReadOnlyDictionary<string, Func<T, object?>> columns)
    {
        if (Key is null || !columns.TryGetValue(Key, out var selector)) return rows;

        var comparer = Comparer<object?>.Create((a, b) => (a, b) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            (string x, string y) => string.Compare(x, y, StringComparison.CurrentCultureIgnoreCase),
            (IComparable x, _) => x.CompareTo(b),
            _ => 0,
        });

        // Empty values last in both directions: sort them separately from the rest.
        var list = rows.ToList();
        var withValue = list.Where(r => selector(r) is not null);
        var sorted = Descending
            ? withValue.OrderByDescending(selector, comparer)
            : withValue.OrderBy(selector, comparer);
        return sorted.Concat(list.Where(r => selector(r) is null));
    }
}
