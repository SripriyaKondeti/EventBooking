using CommunityToolkit.Mvvm.ComponentModel;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Common screen state shared by every ViewModel: loading, empty and error.</summary>
public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    public bool IsNotBusy => !IsBusy;

    /// <summary>Readable message shown by the page's error state. Null when there is no error.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>True when a list loaded successfully but has nothing to show.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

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
            await operation();
            return true;
        }
        catch (Exception ex)
        {
            // Services turn API errors (ProblemDetails) into readable messages.
            ErrorMessage = ex.Message;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
