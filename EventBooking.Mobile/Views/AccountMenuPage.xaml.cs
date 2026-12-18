using EventBooking.Mobile.Controls;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.Views;

public partial class AccountMenuPage : OverlayPage
{
    public AccountMenuPage(UserInfo user)
    {
        InitializeComponent();
        BindingContext = user;
        SetCard(Content);
    }

    private async void OnProfileClicked(object? sender, EventArgs e) => await CloseAsync(nameof(AccountMenuChoice.Profile));
    private async void OnChangePasswordClicked(object? sender, EventArgs e) => await CloseAsync(nameof(AccountMenuChoice.ChangePassword));
    private async void OnSignOutClicked(object? sender, EventArgs e) => await CloseAsync(nameof(AccountMenuChoice.SignOut));
}
