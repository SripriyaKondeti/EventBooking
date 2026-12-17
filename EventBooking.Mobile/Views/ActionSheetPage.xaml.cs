using EventBooking.Mobile.Controls;

namespace EventBooking.Mobile.Views;

public partial class ActionSheetPage : OverlayPage
{
    public ActionSheetPage(string title, string cancel, IEnumerable<string> options)
    {
        InitializeComponent();
        TitleLabel.Text = title;
        CancelButton.Text = cancel;

        var style = (Style)Application.Current!.Resources["MenuRow"];
        foreach (var option in options)
        {
            var row = new MenuButton { Text = option, Style = style };
            row.Clicked += async (_, _) => await CloseAsync(option);
            Options.Add(row);
        }
        SetCard(Content);
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await CloseAsync(null);
}
