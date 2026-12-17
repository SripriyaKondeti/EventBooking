using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Controls;

/// <summary>The profile icon at the top right of the main pages. Opens the account menu.</summary>
public class AccountToolbarItem : ToolbarItem
{
    public AccountToolbarItem()
    {
        Text = "Account"; // the accessible name; only the icon is visible
        IconImageSource = "ic_account.png";
        AutomationId = "Account";
        Priority = 1; // after the page's own buttons
        Clicked += (_, _) =>
            IPlatformApplication.Current?.Services.GetService<AccountMenuViewModel>()?.OpenCommand.Execute(null);
    }
}
