using EventBooking.Mobile.ViewModels;

namespace EventBooking.Tests.Mobile;

public class TableSortTests
{
    private sealed record Row(string Name, int? Seats);

    private static readonly Row[] Rows = [new("banana", 2), new("Apple", null), new("cherry", 5)];

    private static readonly Dictionary<string, Func<Row, object?>> Columns = new()
    {
        ["Name"] = r => r.Name,
        ["Seats"] = r => r.Seats,
    };

    [Fact]
    public void Double_clicking_a_column_sorts_ascending_then_descending_then_ascending()
    {
        var changes = 0;
        var sort = new TableSort(() => changes++);

        Assert.Equal(["banana", "Apple", "cherry"], sort.Apply(Rows, Columns).Select(r => r.Name)); // default order

        sort.Toggle("Name");
        Assert.Equal(["Apple", "banana", "cherry"], sort.Apply(Rows, Columns).Select(r => r.Name)); // case ignored
        Assert.Equal("▲", sort.Arrow("Name"));
        Assert.Equal("", sort.Arrow("Seats"));

        sort.Toggle("Name");
        Assert.Equal(["cherry", "banana", "Apple"], sort.Apply(Rows, Columns).Select(r => r.Name));
        Assert.Equal("▼", sort.Arrow("Name"));

        sort.Toggle("Name");
        Assert.False(sort.Descending);
        Assert.Equal(3, changes);
    }

    [Fact]
    public void Another_column_starts_ascending_and_empty_values_go_last_both_ways()
    {
        var sort = new TableSort(() => { });
        sort.Toggle("Name");
        sort.Toggle("Name"); // descending

        sort.Toggle("Seats");
        Assert.False(sort.Descending);
        Assert.Equal([2, 5, (int?)null], sort.Apply(Rows, Columns).Select(r => r.Seats));

        sort.Toggle("Seats");
        Assert.Equal([5, 2, (int?)null], sort.Apply(Rows, Columns).Select(r => r.Seats));
    }

    [Fact]
    public void An_unknown_column_keeps_the_original_order()
    {
        var sort = new TableSort(() => { });
        sort.Toggle("Nope");
        Assert.Equal(Rows, sort.Apply(Rows, Columns));
    }
}
