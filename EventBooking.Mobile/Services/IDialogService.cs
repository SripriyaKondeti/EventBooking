namespace EventBooking.Mobile.Services;

/// <summary>Lets ViewModels show alerts and prompts without referencing pages.</summary>
public interface IDialogService
{
    Task ShowAlertAsync(string title, string message, string cancel = "OK");
    Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No");

    /// <summary>Returns the entered text, or null if the user cancelled.</summary>
    Task<string?> PromptAsync(string title, string message, string accept = "OK", string cancel = "Cancel");

    /// <summary>Shows a list of choices. Returns the chosen text, or null/cancel text if dismissed.</summary>
    Task<string?> ChooseAsync(string title, string cancel, params string[] options);
}

public sealed class ShellDialogService : IDialogService
{
    public Task ShowAlertAsync(string title, string message, string cancel = "OK") =>
        Shell.Current.DisplayAlertAsync(title, message, cancel);

    public Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No") =>
        Shell.Current.DisplayAlertAsync(title, message, accept, cancel);

    public Task<string?> PromptAsync(string title, string message, string accept = "OK", string cancel = "Cancel") =>
        Shell.Current.DisplayPromptAsync(title, message, accept, cancel);

    public async Task<string?> ChooseAsync(string title, string cancel, params string[] options)
    {
        var choice = await Shell.Current.DisplayActionSheetAsync(title, cancel, null, options);
        return choice == cancel ? null : choice;
    }
}
