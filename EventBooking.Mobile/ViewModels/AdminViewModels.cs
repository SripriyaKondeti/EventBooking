using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Admin home: platform-wide totals, bookings per category and links to the admin screens.
/// The admin's own events, with their own totals, are on the My events tab.
/// </summary>
public partial class AdminDashboardViewModel(IAdminService admin, INavigationService navigation) : BaseViewModel
{
    [ObservableProperty]
    public partial AdminDashboard? Dashboard { get; set; }

    public ObservableCollection<ChartBar> CategoryBars { get; } = [];

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Admin";
        await RunBusyAsync(async () =>
        {
            Dashboard = await admin.GetDashboardAsync();
            CategoryBars.Clear();
            foreach (var bar in ChartBar.From(Dashboard.CategoryStats ?? [], MoneyConverter.FormatAmount))
                CategoryBars.Add(bar);
        });
        IsRefreshing = false;
    }

    [RelayCommand] private Task OpenUsersAsync() => navigation.GoToAsync(AppRoutes.AdminUsers);
    [RelayCommand] private Task OpenCategoriesAsync() => navigation.GoToAsync(AppRoutes.AdminCategories);
    [RelayCommand] private Task OpenLocationsAsync() => navigation.GoToAsync(AppRoutes.AdminLocations);
    [RelayCommand] private Task OpenEventsAsync() => navigation.GoToAsync(AppRoutes.AdminEvents);
    [RelayCommand] private Task OpenPasswordResetsAsync() => navigation.GoToAsync(AppRoutes.AdminPasswordResets);
}

/// <summary>
/// Forgot-password requests. Completing one sets a temporary password, shown once, which the admin
/// gives to the user (there is no email service). Rejecting leaves the password unchanged.
/// </summary>
public partial class AdminPasswordResetsViewModel(IAdminService admin, IDialogService dialogs) : BaseViewModel
{
    public const string PendingFilter = "Pending";
    public const string AllFilter = "All";

    public ObservableCollection<PasswordResetRequestItem> Requests { get; } = [];

    public IReadOnlyList<string> FilterOptions { get; } = [PendingFilter, AllFilter];

    [ObservableProperty]
    public partial string SelectedFilter { get; set; } = PendingFilter;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    partial void OnSelectedFilterChanged(string value) => LoadCommand.Execute(null);

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Password resets";
        await RunBusyAsync(ReloadAsync);
        IsRefreshing = false;
    }

    [RelayCommand]
    private async Task CompleteAsync(PasswordResetRequestItem? item)
    {
        if (item is not { IsPending: true }) return;
        if (!await dialogs.ConfirmAsync("Reset password",
                $"Reset the password for {item.FullName}?",
                "Reset password", "Back"))
            return;

        PasswordResetCompleted? result = null;
        if (!await RunBusyAsync(async () => result = await admin.CompletePasswordResetAsync(item.PasswordResetRequestId)))
        {
            await RefreshAfterFailureAsync();
            return;
        }

        await dialogs.ShowAlertAsync("Temporary password",
            $"{item.FullName}: {result!.TemporaryPassword}\n\nShown only once. Share it with the user.",
            "Done");

        await RunBusyAsync(ReloadAsync);
        if (!HasError) SuccessMessage = $"Password reset for {item.FullName}.";
    }

    [RelayCommand]
    private async Task RejectAsync(PasswordResetRequestItem? item)
    {
        if (item is not { IsPending: true }) return;
        if (!await dialogs.ConfirmAsync("Reject request",
                $"Reject the request from {item.FullName}?", "Reject", "Back"))
            return;

        if (!await RunBusyAsync(() => admin.RejectPasswordResetAsync(item.PasswordResetRequestId)))
        {
            await RefreshAfterFailureAsync();
            return;
        }

        await RunBusyAsync(ReloadAsync);
        if (!HasError) SuccessMessage = $"Request from {item.FullName} rejected.";
    }

    private async Task ReloadAsync()
    {
        var status = SelectedFilter == PendingFilter ? PasswordResetStatus.Pending : (PasswordResetStatus?)null;
        var list = await admin.GetPasswordResetsAsync(status);
        Requests.Clear();
        foreach (var r in list) Requests.Add(r);
        IsEmpty = Requests.Count == 0;
    }

    /// <summary>For example another admin handled it first: show the current list and keep the error.</summary>
    private async Task RefreshAfterFailureAsync()
    {
        var error = ErrorMessage;
        await RunBusyAsync(ReloadAsync);
        ErrorMessage ??= error;
    }
}

/// <summary>All users: change role (User / Organizer / Admin) and activate or deactivate accounts.</summary>
public partial class AdminUsersViewModel(IAdminService admin, IDialogService dialogs, IAuthService auth) : BaseViewModel
{
    private IReadOnlyList<AdminUser> _all = [];

    public ObservableCollection<AdminUser> Users { get; } = [];

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    partial void OnSearchTextChanged(string? value) => ApplyFilter();

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Users";
        await RunBusyAsync(async () =>
        {
            _all = await admin.GetUsersAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private async Task ManageAsync(AdminUser? user)
    {
        if (user is null) return;
        if (user.UserId == auth.CurrentUser?.UserId)
        {
            await dialogs.ShowAlertAsync("Your account", "You can't change your own role or deactivate yourself.");
            return;
        }

        var roleOptions = Enum.GetValues<UserRole>().Where(r => r != user.Role).Select(r => $"Make {r}");
        var choice = await dialogs.ChooseAsync($"{user.FullName} ({user.Role})", "Close", [.. roleOptions]);
        if (choice is null) return;

        var role = Enum.Parse<UserRole>(choice["Make ".Length..]);
        await UpdateAsync(() => admin.ChangeRoleAsync(user.UserId, role),
            $"{user.FullName} is now {role}. They need to sign in again to use the new role.");
    }

    [RelayCommand]
    private Task ToggleActiveAsync(AdminUser? user) => SetActiveAsync(user, user?.IsActive != true);

    public async Task<bool> SetActiveAsync(AdminUser? user, bool isActive)
    {
        if (user is null) return false;
        if (user.UserId == auth.CurrentUser?.UserId)
        {
            await dialogs.ShowAlertAsync("Your account", "You can't deactivate your own account.");
            return false;
        }

        var confirmed = isActive
            ? await dialogs.ConfirmAsync("Activate account",
                $"Activate {user.FullName}? They will be able to sign in again.", "Activate", "Cancel")
            : await dialogs.ConfirmAsync("Deactivate account",
                $"{user.FullName} will be signed out and can't sign in until reactivated.", "Deactivate", "Cancel");
        if (!confirmed) return false;

        var ok = await RunBusyAsync(async () =>
        {
            var updated = await admin.SetUserActiveAsync(user.UserId, isActive);
            _all = _all.Select(u => u.UserId == updated.UserId ? updated : u).ToList();
            ApplyFilter();
        });
        if (ok) SuccessMessage = isActive ? "Account activated." : "Account deactivated.";
        return ok;
    }

    private async Task UpdateAsync(Func<Task<AdminUser>> change, string success)
    {
        var ok = await RunBusyAsync(async () =>
        {
            var updated = await change();
            _all = _all.Select(u => u.UserId == updated.UserId ? updated : u).ToList();
            ApplyFilter();
        });
        if (ok) SuccessMessage = success;
    }

    private void ApplyFilter()
    {
        var text = SearchText?.Trim();
        var matches = string.IsNullOrEmpty(text)
            ? _all
            : _all.Where(u => u.FullName.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                              u.Email.Contains(text, StringComparison.OrdinalIgnoreCase));
        Users.Clear();
        foreach (var u in matches) Users.Add(u);
        IsEmpty = Users.Count == 0;
    }
}

/// <summary>Event categories: add, rename, activate / deactivate (never deleted, events keep them).</summary>
public partial class AdminCategoriesViewModel(IAdminService admin, IDialogService dialogs) : BaseViewModel
{
    public ObservableCollection<AdminCategory> Categories { get; } = [];

    /// <summary>Null = the form adds a new category.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    public partial AdminCategory? Editing { get; set; }

    public string FormTitle => Editing is null ? "Add category" : $"Edit {Editing.Name}";

    /// <summary>True while the add / edit pop-up is shown over the table.</summary>
    [ObservableProperty] public partial bool IsFormOpen { get; set; }

    [ObservableProperty] public partial string Name { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Description { get; set; }
    [ObservableProperty] public partial string? IconName { get; set; }

    public string? Validate()
    {
        if (Name.Trim().Length is < 2 or > 100) return "Name must be 2 to 100 characters.";
        if (Description?.Trim().Length > 500) return "Description can't be longer than 500 characters.";
        if (IconName?.Trim().Length > 50) return "Icon name can't be longer than 50 characters.";
        return null;
    }

    [RelayCommand]
    private Task LoadAsync()
    {
        Title = "Categories";
        return RunBusyAsync(async () =>
        {
            var list = await admin.GetCategoriesAsync();
            Categories.Clear();
            foreach (var c in list) Categories.Add(c);
            IsEmpty = Categories.Count == 0;
        });
    }

    [RelayCommand]
    private void Edit(AdminCategory? category)
    {
        Fill(category);
        IsFormOpen = true;
    }

    [RelayCommand]
    private void CloseForm()
    {
        IsFormOpen = false;
        Fill(null);
    }

    private void Fill(AdminCategory? category)
    {
        Editing = category;
        Name = category?.Name ?? string.Empty;
        Description = category?.Description;
        IconName = category?.IconName;
        ErrorMessage = null;
    }

    [RelayCommand]
    private void New() => Edit(null);

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = Validate();
        if (HasError) return;

        var request = new SaveCategoryRequest(Name.Trim(), Blank(Description), Blank(IconName));
        var editing = Editing;
        var ok = await RunBusyAsync(async () =>
        {
            var saved = editing is null
                ? await admin.CreateCategoryAsync(request)
                : await admin.UpdateCategoryAsync(editing.CategoryId, request);
            Upsert(saved);
        });
        if (ok)
        {
            CloseForm();
            SuccessMessage = editing is null ? "Category added." : "Category saved.";
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(AdminCategory? category)
    {
        if (category is null) return;
        var isActivating = !category.IsActive;
        var confirmed = isActivating
            ? await dialogs.ConfirmAsync("Activate category",
                $"Make {category.Name} available for new events?", "Activate", "Cancel")
            : await dialogs.ConfirmAsync("Deactivate category",
                $"{category.Name} will be hidden from new events. Existing events keep it.",
                "Deactivate", "Cancel");
        if (!confirmed)
            return;
        await SetActiveAsync(category, !category.IsActive);
    }

    public async Task<bool> SetActiveAsync(AdminCategory? category, bool isActive)
    {
        if (category is null) return false;
        var ok = await RunBusyAsync(async () =>
            Upsert(await admin.SetCategoryActiveAsync(category.CategoryId, isActive)));
        if (ok) SuccessMessage = isActive
            ? $"{category.Name} is available again."
            : $"{category.Name} is hidden from new events. Existing events keep it.";
        return ok;
    }

    private void Upsert(AdminCategory saved)
    {
        var index = Categories.ToList().FindIndex(c => c.CategoryId == saved.CategoryId);
        if (index >= 0) Categories[index] = saved;
        else Categories.Add(saved);
        IsEmpty = Categories.Count == 0;
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

/// <summary>Predefined venues: add, edit, activate / deactivate (never deleted, events keep them).</summary>
public partial class AdminLocationsViewModel(IAdminService admin, IDialogService dialogs) : BaseViewModel
{
    public ObservableCollection<AdminLocation> Locations { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FormTitle))]
    public partial AdminLocation? Editing { get; set; }

    public string FormTitle => Editing is null ? "Add venue" : $"Edit {Editing.VenueName}";

    /// <summary>True while the add / edit pop-up is shown over the table.</summary>
    [ObservableProperty] public partial bool IsFormOpen { get; set; }

    [ObservableProperty] public partial string City { get; set; } = string.Empty;
    [ObservableProperty] public partial string VenueName { get; set; } = string.Empty;
    [ObservableProperty] public partial string Address { get; set; } = string.Empty;
    [ObservableProperty] public partial string? State { get; set; }

    public string? Validate()
    {
        if (City.Trim().Length is < 2 or > 100) return "City must be 2 to 100 characters.";
        if (VenueName.Trim().Length is < 2 or > 150) return "Venue name must be 2 to 150 characters.";
        if (Address.Trim().Length is < 2 or > 300) return "Address must be 2 to 300 characters.";
        if (State?.Trim().Length > 100) return "State can't be longer than 100 characters.";
        return null;
    }

    [RelayCommand]
    private Task LoadAsync()
    {
        Title = "Venues";
        return RunBusyAsync(async () =>
        {
            var list = await admin.GetLocationsAsync();
            Locations.Clear();
            foreach (var l in list.OrderBy(l => l.City).ThenBy(l => l.VenueName)) Locations.Add(l);
            IsEmpty = Locations.Count == 0;
        });
    }

    [RelayCommand]
    private void Edit(AdminLocation? location)
    {
        Fill(location);
        IsFormOpen = true;
    }

    [RelayCommand]
    private void CloseForm()
    {
        IsFormOpen = false;
        Fill(null);
    }

    private void Fill(AdminLocation? location)
    {
        Editing = location;
        City = location?.City ?? string.Empty;
        VenueName = location?.VenueName ?? string.Empty;
        Address = location?.Address ?? string.Empty;
        State = location?.State;
        ErrorMessage = null;
    }

    [RelayCommand]
    private void New() => Edit(null);

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = Validate();
        if (HasError) return;

        var request = new SaveLocationRequest(City.Trim(), VenueName.Trim(), Address.Trim(),
            string.IsNullOrWhiteSpace(State) ? null : State.Trim());
        var editing = Editing;
        var ok = await RunBusyAsync(async () =>
        {
            var saved = editing is null
                ? await admin.CreateLocationAsync(request)
                : await admin.UpdateLocationAsync(editing.LocationId, request);
            Upsert(saved);
        });
        if (ok)
        {
            CloseForm();
            SuccessMessage = editing is null ? "Venue added." : "Venue saved.";
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(AdminLocation? location)
    {
        if (location is null) return;
        var isActivating = !location.IsActive;
        var confirmed = isActivating
            ? await dialogs.ConfirmAsync("Activate venue",
                $"Make {location.VenueName} available for new events?", "Activate", "Cancel")
            : await dialogs.ConfirmAsync("Deactivate venue",
                $"{location.VenueName} will be hidden from new events. Existing events keep it.",
                "Deactivate", "Cancel");
        if (!confirmed)
            return;
        await SetActiveAsync(location, !location.IsActive);
    }

    public async Task<bool> SetActiveAsync(AdminLocation? location, bool isActive)
    {
        if (location is null) return false;
        var ok = await RunBusyAsync(async () =>
            Upsert(await admin.SetLocationActiveAsync(location.LocationId, isActive)));
        if (ok) SuccessMessage = isActive
            ? $"{location.VenueName} is available again."
            : $"{location.VenueName} is hidden from new events. Existing events keep it.";
        return ok;
    }

    private void Upsert(AdminLocation saved)
    {
        var index = Locations.ToList().FindIndex(l => l.LocationId == saved.LocationId);
        if (index >= 0) Locations[index] = saved;
        else Locations.Add(saved);
        IsEmpty = Locations.Count == 0;
    }
}

/// <summary>Every event record (drafts, cancelled, past): feature on Home, edit, cancel or see attendees.</summary>
public partial class AdminEventsViewModel(IAdminService admin, INavigationService navigation, IDialogService dialogs) : BaseViewModel
{
    public const int PageSize = 20;
    private int _page;

    public ObservableCollection<EventSummary> Events { get; } = [];

    /// <summary>"All" plus each status.</summary>
    public IReadOnlyList<string> StatusOptions { get; } = ["All", .. Enum.GetNames<EventStatus>()];

    [ObservableProperty] public partial string? SearchText { get; set; }
    [ObservableProperty] public partial string SelectedStatus { get; set; } = "All";
    [ObservableProperty] public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadMoreCommand))]
    public partial bool HasMore { get; set; }

    partial void OnSelectedStatusChanged(string value) => LoadCommand.Execute(null);

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "All events";
        await RunBusyAsync(() => LoadPageAsync(1));
        IsRefreshing = false;
    }

    [RelayCommand(CanExecute = nameof(HasMore))]
    private Task LoadMoreAsync() => RunBusyAsync(() => LoadPageAsync(_page + 1));

    [RelayCommand]
    private async Task ManageAsync(EventSummary? item)
    {
        if (item is null) return;

        const string view = "View details", edit = "Edit or cancel", attendees = "Attendees and stats";
        var feature = item.IsFeatured ? "Remove from featured" : "Feature on Home";
        // Only published, not-finished events can be featured; un-featuring is always allowed.
        string[] options = (item.Status == EventStatus.Published && !item.IsCompleted) || item.IsFeatured
            ? [view, edit, attendees, feature]
            : [view, edit, attendees];

        switch (await dialogs.ChooseAsync(item.Title, "Close", options))
        {
            case view:
                await navigation.GoToAsync(AppRoutes.EventDetails, new Dictionary<string, object> { [NavParams.EventId] = item.EventId });
                break;
            case edit:
                await navigation.GoToAsync(AppRoutes.EventEditor, new Dictionary<string, object> { [NavParams.EventId] = item.EventId });
                break;
            case attendees:
                await navigation.GoToAsync(AppRoutes.Attendees, new Dictionary<string, object> { [NavParams.EventId] = item.EventId });
                break;
            case { } c when c == feature:
                var ok = await RunBusyAsync(async () =>
                {
                    var updated = await admin.SetFeaturedAsync(item.EventId, !item.IsFeatured);
                    var index = Events.IndexOf(item);
                    if (index >= 0) Events[index] = item with { IsFeatured = updated.IsFeatured };
                });
                if (ok) SuccessMessage = item.IsFeatured ? "Removed from featured." : "Now featured on Home.";
                break;
        }
    }

    private async Task LoadPageAsync(int page)
    {
        var status = Enum.TryParse<EventStatus>(SelectedStatus, out var s) ? s : (EventStatus?)null;
        var result = await admin.GetEventsAsync(new AdminEventQuery
        {
            Keyword = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
            Status = status,
            Page = page,
            PageSize = PageSize,
        });
        if (page == 1) Events.Clear();
        foreach (var e in result.Items) Events.Add(e);
        _page = page;
        HasMore = result.HasNextPage;
        IsEmpty = Events.Count == 0;
    }
}
