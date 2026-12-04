using CommunityToolkit.Mvvm.ComponentModel;

namespace EventBooking.Mobile.ViewModels;

/// <summary>Common screen state shared by every ViewModel.</summary>
public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    public bool IsNotBusy => !IsBusy;
}
