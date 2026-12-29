using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Notification history, newest first, with read/unread state. Tapping one marks it read and
/// opens the related booking or event.
/// </summary>
public partial class NotificationsViewModel : BaseViewModel
{
    public const int PageSize = 20;

    private readonly INotificationService _notifications;
    private readonly INavigationService _navigation;
    private int _page;

    public NotificationsViewModel(INotificationService notifications, INavigationService navigation)
    {
        _notifications = notifications;
        _navigation = navigation;
        Title = "Notifications";
    }

    public ObservableCollection<AppNotification> Items { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MarkAllReadCommand))]
    [NotifyPropertyChangedFor(nameof(HasUnread))]
    public partial int UnreadCount { get; set; }

    public bool HasUnread => UnreadCount > 0;

    [ObservableProperty]
    public partial bool UnreadOnly { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadMoreCommand))]
    public partial bool HasMore { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    partial void OnUnreadOnlyChanged(bool value) => LoadCommand.Execute(null);

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunBusyAsync(() => LoadPageAsync(1));
        IsRefreshing = false;
    }

    [RelayCommand(CanExecute = nameof(HasMore))]
    private Task LoadMoreAsync() => RunBusyAsync(() => LoadPageAsync(_page + 1));

    [RelayCommand]
    private async Task OpenAsync(AppNotification? item)
    {
        if (item is null) return;

        if (!item.IsRead)
        {
            var ok = await RunBusyAsync(async () =>
            {
                var updated = await _notifications.MarkReadAsync(item.NotificationId);
                var index = Items.IndexOf(item);
                if (UnreadOnly) Items.Remove(item);
                else if (index >= 0) Items[index] = updated;
                UnreadCount = Math.Max(0, UnreadCount - 1);
                IsEmpty = Items.Count == 0;
            });
            if (!ok) return;
        }

        if (item.Type == NotificationType.PasswordResetRequested)
            await _navigation.GoToAsync(AppRoutes.AdminPasswordResets);
        else if (item.BookingId is int bookingId)
            await _navigation.GoToAsync(AppRoutes.BookingDetails, new Dictionary<string, object> { [NavParams.BookingId] = bookingId });
        else if (item.EventId is int eventId)
            await _navigation.GoToAsync(AppRoutes.EventDetails, new Dictionary<string, object> { [NavParams.EventId] = eventId });
    }

    private bool CanMarkAllRead() => HasUnread;

    [RelayCommand(CanExecute = nameof(CanMarkAllRead))]
    private async Task MarkAllReadAsync()
    {
        var ok = await RunBusyAsync(async () =>
        {
            await _notifications.MarkAllReadAsync();
            UnreadCount = 0;
        });
        if (ok)
        {
            SuccessMessage = "All notifications marked as read.";
            await RunBusyAsync(() => LoadPageAsync(1));
            SuccessMessage = "All notifications marked as read.";
        }
    }

    private async Task LoadPageAsync(int page)
    {
        var result = await _notifications.GetAsync(UnreadOnly, page, PageSize);
        if (page == 1) Items.Clear();
        foreach (var n in result.Items) Items.Add(n);

        _page = page;
        HasMore = result.HasNextPage;
        UnreadCount = result.UnreadCount;
        IsEmpty = Items.Count == 0;
    }
}
