using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Helpers;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Forgot password. There is no email service: the request goes to the administrators, who set a
/// temporary password and give it to the user. Receives <see cref="NavParams.Email"/> from Login.
/// </summary>
public partial class ForgotPasswordViewModel : BaseViewModel, IQueryAttributable
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public ForgotPasswordViewModel(IAuthService auth, INavigationService navigation)
    {
        _auth = auth;
        _navigation = navigation;
        Title = "Forgot Password";
    }

    [ObservableProperty]
    public partial string Email { get; set; } = string.Empty;

    /// <summary>True once the request is sent: the form is replaced by what happens next.</summary>
    [ObservableProperty]
    public partial bool IsSent { get; set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(NavParams.Email, out var email) && email is string text)
            Email = text;
    }

    /// <summary>Shows a message under the email if it needs one; returns it, or null when the form is valid.</summary>
    public string? Validate()
    {
        Errors.Set(nameof(Email), string.IsNullOrWhiteSpace(Email) ? "Email is required."
            : !InputValidator.IsValidEmail(Email) ? "Enter the email address you sign in with." : null);
        return Errors.First;
    }

    [RelayCommand]
    private async Task SendAsync()
    {
        ErrorMessage = null;
        if (Validate() is not null) return;

        // The API answers the same way for unknown emails, so this message doesn't say whether the account exists.
        if (await RunBusyAsync(() => _auth.RequestPasswordResetAsync(Email.Trim().ToLowerInvariant())))
            IsSent = true;
    }

    [RelayCommand]
    private Task BackToLoginAsync() => _navigation.GoBackAsync();
}
