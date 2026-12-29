namespace EventBooking.Mobile.Controls;

/// <summary>
/// Places its children side by side, two per row (one on phones), all columns equally wide.
/// For cards from BindableLayout inside a scrolling page: a FlexLayout with percentage widths gets no height there.
/// </summary>
public sealed class CardGrid : Grid
{
    private readonly int _columns = DeviceInfo.Idiom == DeviceIdiom.Phone ? 1 : 2;

    public CardGrid()
    {
        for (var i = 0; i < _columns; i++) ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        ColumnSpacing = RowSpacing = 14;
    }

    protected override void OnChildAdded(Element child)
    {
        base.OnChildAdded(child);
        PlaceChildren();
    }

    protected override void OnChildRemoved(Element child, int oldLogicalIndex)
    {
        base.OnChildRemoved(child, oldLogicalIndex);
        PlaceChildren();
    }

    private void PlaceChildren()
    {
        var rows = (Children.Count + _columns - 1) / _columns;
        while (RowDefinitions.Count < rows) RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        while (RowDefinitions.Count > rows) RowDefinitions.RemoveAt(RowDefinitions.Count - 1);

        for (var i = 0; i < Children.Count; i++)
        {
            this.SetRow(Children[i], i / _columns);
            this.SetColumn(Children[i], i % _columns);
        }
    }
}
