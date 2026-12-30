namespace EventBooking.Mobile.Controls;

/// <summary>
/// The red message under a form field (bind Text to <c>Errors[Field]</c>); takes no space when there is none.
/// Looks like the messages on Create Account.
/// </summary>
public sealed class FieldError : Label
{
    public FieldError()
    {
        FontSize = 12;
        Margin = new Thickness(0, -4, 0, 0);
        IsVisible = false;
        this.SetAppThemeColor(TextColorProperty, (Color)Application.Current!.Resources["Danger"], Color.FromArgb("#F87171"));
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(Text)) IsVisible = !string.IsNullOrEmpty(Text);
    }
}
