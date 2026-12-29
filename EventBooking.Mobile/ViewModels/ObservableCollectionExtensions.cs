using System.Collections.ObjectModel;

namespace EventBooking.Mobile.ViewModels;

internal static class ObservableCollectionExtensions
{
    /// <summary>
    /// Makes the collection equal to <paramref name="items"/>, changing only the rows that differ.
    /// Use it for lists shown with BindableLayout that reload when a page appears: Clear() there empties the
    /// native panel, which crashes the Windows app when coming back to the page.
    /// </summary>
    public static void SyncWith<T>(this ObservableCollection<T> target, IEnumerable<T> items)
    {
        var index = 0;
        foreach (var item in items)
        {
            if (index == target.Count) target.Add(item);
            else if (!EqualityComparer<T>.Default.Equals(target[index], item)) target[index] = item;
            index++;
        }
        while (target.Count > index) target.RemoveAt(target.Count - 1);
    }
}
