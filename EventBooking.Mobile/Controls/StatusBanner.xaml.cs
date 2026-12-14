using System.ComponentModel;
using System.Windows.Input;
using EventBooking.Mobile.ViewModels;

namespace EventBooking.Mobile.Controls;

/// <summary>
/// Shows a spinner while loading, errors and success messages. Retry appears only when the page
/// has a RetryCommand and the error is temporary (BaseViewModel.CanRetry).
/// </summary>
public partial class StatusBanner : ContentView
{
    public static readonly BindableProperty RetryCommandProperty = BindableProperty.Create(
        nameof(RetryCommand), typeof(ICommand), typeof(StatusBanner),
        propertyChanged: (b, _, _) => ((StatusBanner)b).UpdateRetry());

    private BaseViewModel? _viewModel;

    public StatusBanner()
    {
        InitializeComponent();
    }

    /// <summary>Runs when the user taps Retry. No button when not set.</summary>
    public ICommand? RetryCommand
    {
        get => (ICommand?)GetValue(RetryCommandProperty);
        set => SetValue(RetryCommandProperty, value);
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_viewModel is not null) _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel = BindingContext as BaseViewModel;
        if (_viewModel is not null) _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        UpdateRetry();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BaseViewModel.CanRetry)) UpdateRetry();
    }

    private void UpdateRetry() => RetryButton.IsVisible = RetryCommand is not null && _viewModel?.CanRetry == true;

    private void OnRetryClicked(object? sender, EventArgs e)
    {
        if (RetryCommand?.CanExecute(null) == true) RetryCommand.Execute(null);
    }
}
