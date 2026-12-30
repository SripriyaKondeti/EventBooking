using CommunityToolkit.Mvvm.ComponentModel;
using EventBooking.Mobile.Services.Api;
using System.Globalization;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Common screen state shared by every ViewModel: loading (IsBusy), failure (ErrorMessage),
/// empty (IsEmpty) and success (SuccessMessage).
/// </summary>
public abstract partial class BaseViewModel : ObservableObject
{
    protected BaseViewModel() => Errors = new Helpers.FormErrors(this);

    /// <summary>Messages under the form's fields (Controls/FieldError); the banner (ErrorMessage) is for the server's answers.</summary>
    public Helpers.FormErrors Errors { get; }

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy), nameof(ShowEmptyState))]
    public partial bool IsBusy { get; set; }

    public bool IsNotBusy => !IsBusy;

    /// <summary>Readable message shown by the page's error state. Null when there is no error.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError), nameof(ShowEmptyState))]
    public partial string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>Only show an empty list after a successful load has finished.</summary>
    public bool ShowEmptyState => IsEmpty && !HasError && !IsBusy;

    /// <summary>
    /// True when the current error is temporary (offline, timeout, server error), so reloading may help.
    /// Validation and business-rule errors leave it false: the user has to change something instead.
    /// </summary>
    [ObservableProperty]
    public partial bool CanRetry { get; set; }

    partial void OnErrorMessageChanged(string? value) => CanRetry = false;

    /// <summary>Short confirmation shown after an action worked ("Saved"). Null when there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSuccess))]
    public partial string? SuccessMessage { get; set; }

    public bool HasSuccess => !string.IsNullOrEmpty(SuccessMessage);

    /// <summary>True when a list loaded successfully but has nothing to show.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyState))]
    public partial bool IsEmpty { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LastUpdatedLabel))]
    public partial DateTime? LastUpdatedAt { get; set; }

    public string LastUpdatedLabel => LastUpdatedAt is { } updated
        ? $"Updated {updated.ToString("h:mm tt", CultureInfo.CurrentCulture)}"
        : "Not Yet Synced";

    /// <summary>
    /// Runs an operation with IsBusy set and turns any failure into ErrorMessage,
    /// so every command handles loading and errors the same way.
    /// Returns false if the operation failed or another one was already running.
    /// </summary>
    protected async Task<bool> RunBusyAsync(Func<Task> operation)
    {
        if (IsBusy) return false;

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            SuccessMessage = null;
            await operation();
            LastUpdatedAt = DateTime.Now;
            return true;
        }
        catch (OperationCanceledException)
        {
            return false; // the page was left; nothing to show
        }
        catch (Exception ex)
        {
            // ApiClient turns API errors (ProblemDetails, offline, timeouts) into readable messages.
            ErrorMessage = ex.Message;
            CanRetry = ex is ApiException { IsNetworkError: true } or ApiException { StatusCode: >= System.Net.HttpStatusCode.InternalServerError };
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
