using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Models;
using EventBooking.Mobile.Services;

namespace EventBooking.Mobile.ViewModels;

/// <summary>
/// Admin home: platform-wide totals, waiting password resets, the next events, bookings per category and links to the admin screens.
/// The admin's own events, with their own totals, are on the My events tab.
/// </summary>
public partial class AdminDashboardViewModel(IAdminService admin, IEventService events, INavigationService navigation) : SectionedHomeViewModel
{
    public override string LinksTitle => "Management";
    public override string DetailTitle => "Statistics by category";
    public override IReadOnlyList<ManagementLink> Links => field ??=
    [
        new("Users and Roles", "ic_users.png", OpenUsersCommand),
        new("All Events", "ic_calendar.png", OpenEventsCommand),
        new("Categories", "ic_tag.png", OpenCategoriesCommand),
        new("Venues", "ic_pin.png", OpenLocationsCommand),
        new("Password Resets", "ic_lock.png", OpenPasswordResetsCommand),
        new("My Events", "ic_ticket.png", OpenMyEventsCommand),
        new("Explore Events", "ic_search.png", OpenExploreCommand),
    ];

    [ObservableProperty]
    public partial AdminDashboard? Dashboard { get; set; }

    public const int UpcomingCount = 4;

    public ObservableCollection<ChartBar> CategoryBars { get; } = [];

    /// <summary>Dashboard: the soonest published events of all organizers.</summary>
    public ObservableCollection<EventSummary> UpcomingEvents { get; } = [];

    /// <summary>Set after loading, so the "none" text does not flash up first.</summary>
    [ObservableProperty]
    public partial bool HasNoUpcoming { get; set; }

    /// <summary>Forgot-password requests that nobody has handled yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingResets))]
    public partial int PendingResets { get; set; }

    public bool HasPendingResets => PendingResets > 0;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Admin";
        await RunBusyAsync(async () =>
        {
            var dashboardTask = admin.GetDashboardAsync();
            var upcomingTask = events.GetEventsAsync(new EventQuery { PageSize = UpcomingCount });
            var resetsTask = admin.GetPasswordResetsAsync(PasswordResetStatus.Pending);
            await Task.WhenAll(dashboardTask, upcomingTask, resetsTask);

            Dashboard = dashboardTask.Result;
            UpcomingEvents.SyncWith(upcomingTask.Result.Items);
            HasNoUpcoming = UpcomingEvents.Count == 0;
            PendingResets = resetsTask.Result.Count;
            CategoryBars.SyncWith(ChartBar.From(Dashboard.CategoryStats ?? [], MoneyConverter.FormatAmount));
        });
        IsRefreshing = false;
    }

    /// <summary>An event on the dashboard: opens its attendees and seat numbers.</summary>
    [RelayCommand]
    private Task OpenEventAsync(EventSummary? item) =>
        item is null ? Task.CompletedTask : navigation.GoToAsync(AppRoutes.Attendees,
            new Dictionary<string, object> { [NavParams.EventId] = item.EventId });

    [RelayCommand] private Task OpenUsersAsync() => navigation.GoToAsync(AppRoutes.AdminUsers);
    [RelayCommand] private Task OpenCategoriesAsync() => navigation.GoToAsync(AppRoutes.AdminCategories);
    [RelayCommand] private Task OpenLocationsAsync() => navigation.GoToAsync(AppRoutes.AdminLocations);
    [RelayCommand] private Task OpenEventsAsync() => navigation.GoToAsync(AppRoutes.AdminEvents);
    [RelayCommand] private Task OpenPasswordResetsAsync() => navigation.GoToAsync(AppRoutes.AdminPasswordResets);
    [RelayCommand] private Task OpenMyEventsAsync() => navigation.GoToAsync($"//{AppRoutes.MyEvents}");
    [RelayCommand] private Task OpenExploreAsync() => navigation.GoToAsync($"//{AppRoutes.Explore}");
}

/// <summary>A link in the sidebar of a Home, listed under Management.</summary>
public sealed record ManagementLink(string Title, string Icon, System.Windows.Input.ICommand OpenCommand);

/// <summary>
/// Forgot-password requests. Completing one sets a temporary password, shown once, which the admin
/// gives to the user (there is no email service). Rejecting leaves the password unchanged.
/// </summary>
public partial class AdminPasswordResetsViewModel(IAdminService admin, IDialogService dialogs) : BaseViewModel
{
    private const int PageSize = 10;
    private IReadOnlyList<PasswordResetRequestItem> _filtered = [];
    private int _currentPage = 1;
    public const string PendingFilter = "Pending";
    public const string AllFilter = "All";

    public ObservableCollection<PasswordResetRequestItem> Requests { get; } = [];
    public string ResultsSummary => _filtered.Count == 1 ? "1 request" : $"{_filtered.Count} requests";
    public int CurrentPage => _currentPage;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)PageSize));
    public string PageLabel => $"Page {_currentPage} of {TotalPages}";
    public bool CanGoPrevious => _currentPage > 1;
    public bool CanGoNext => _currentPage < TotalPages;

    public IReadOnlyList<string> FilterOptions { get; } = [PendingFilter, AllFilter];

    [ObservableProperty]
    public partial string SelectedFilter { get; set; } = PendingFilter;

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    partial void OnSelectedFilterChanged(string value) => LoadCommand.Execute(null);

    [RelayCommand]
    private void PreviousPage() => SetPage(_currentPage - 1);

    [RelayCommand]
    private void NextPage() => SetPage(_currentPage + 1);

    private void SetPage(int page)
    {
        if (page < 1 || page > TotalPages || page == _currentPage) return;
        _currentPage = page;
        ShowPage();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Password Resets";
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
        _filtered = list;
        _currentPage = 1;
        ShowPage();
    }

    private void ShowPage()
    {
        Requests.Clear();
        foreach (var r in _filtered.Skip((_currentPage - 1) * PageSize).Take(PageSize)) Requests.Add(r);
        IsEmpty = _filtered.Count == 0;
        OnPropertyChanged(nameof(ResultsSummary));
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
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
    private const int PageSize = 7;
    private IReadOnlyList<AdminUser> _all = [];
    private IReadOnlyList<AdminUser> _filtered = [];
    private int _currentPage = 1;

    public ObservableCollection<AdminUser> Users { get; } = [];
    public string ResultsSummary => _filtered.Count == 1 ? "1 user" : $"{_filtered.Count} users";
    public int CurrentPage => _currentPage;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)PageSize));
    public string PageLabel => $"Page {_currentPage} of {TotalPages}";
    public bool CanGoPrevious => _currentPage > 1;
    public bool CanGoNext => _currentPage < TotalPages;
    public IReadOnlyList<string> RoleOptions { get; } = ["All roles", .. Enum.GetNames<UserRole>()];
    public IReadOnlyList<string> StatusOptions { get; } = ["All statuses", "Active", "Inactive"];

    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial string SelectedRole { get; set; } = "All roles";

    [ObservableProperty]
    public partial string SelectedStatus { get; set; } = "All statuses";

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    partial void OnSearchTextChanged(string? value) => ApplyFilter();
    partial void OnSelectedRoleChanged(string value) => ApplyFilter();
    partial void OnSelectedStatusChanged(string value) => ApplyFilter();

    [RelayCommand] private void PreviousPage() => SetPage(_currentPage - 1);
    [RelayCommand] private void NextPage() => SetPage(_currentPage + 1);

    private void SetPage(int page)
    {
        if (page < 1 || page > TotalPages || page == _currentPage) return;
        _currentPage = page;
        ShowPage();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Users";
        await RunBusyAsync(async () =>
        {
            _all = (await admin.GetUsersAsync()).Select(u => u with { IsMe = u.UserId == auth.CurrentUser?.UserId }).ToList();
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
        IEnumerable<AdminUser> matches = _all;
        if (!string.IsNullOrEmpty(text))
            matches = matches.Where(u => u.FullName.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                         u.Email.Contains(text, StringComparison.OrdinalIgnoreCase));
        if (SelectedRole != "All roles" && Enum.TryParse<UserRole>(SelectedRole, out var role))
            matches = matches.Where(u => u.Role == role);
        if (SelectedStatus == "Active") matches = matches.Where(u => u.IsActive);
        if (SelectedStatus == "Inactive") matches = matches.Where(u => !u.IsActive);
        _filtered = matches.ToList();
        _currentPage = 1;
        ShowPage();
    }

    private void ShowPage()
    {
        Users.Clear();
        foreach (var u in _filtered.Skip((_currentPage - 1) * PageSize).Take(PageSize)) Users.Add(u);
        IsEmpty = _filtered.Count == 0;
        OnPropertyChanged(nameof(ResultsSummary));
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }
}

/// <summary>Event categories: add, rename, activate / deactivate (never deleted, events keep them).</summary>
public partial class AdminCategoriesViewModel(IAdminService admin, IDialogService dialogs) : BaseViewModel
{
    private const int PageSize = 7;
    private IReadOnlyList<AdminCategory> _all = [];
    private IReadOnlyList<AdminCategory> _filtered = [];
    private int _currentPage = 1;
    public ObservableCollection<AdminCategory> Categories { get; } = [];
    public string ResultsSummary => _filtered.Count == 1 ? "1 category" : $"{_filtered.Count} categories";
    public int CurrentPage => _currentPage;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)PageSize));
    public string PageLabel => $"Page {_currentPage} of {TotalPages}";
    public bool CanGoPrevious => _currentPage > 1;
    public bool CanGoNext => _currentPage < TotalPages;
    public IReadOnlyList<string> StatusOptions { get; } = ["All statuses", "Active", "Inactive"];

    [ObservableProperty] public partial string? SearchText { get; set; }
    [ObservableProperty] public partial string SelectedStatus { get; set; } = "All statuses";
    partial void OnSearchTextChanged(string? value) => ApplyFilter();
    partial void OnSelectedStatusChanged(string value) => ApplyFilter();

    [RelayCommand] private void PreviousPage() => SetPage(_currentPage - 1);
    [RelayCommand] private void NextPage() => SetPage(_currentPage + 1);

    private void SetPage(int page)
    {
        if (page < 1 || page > TotalPages || page == _currentPage) return;
        _currentPage = page;
        ShowPage();
    }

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
    [ObservableProperty] public partial bool IsRefreshing { get; set; }

    public string? Validate()
    {
        if (Name.Trim().Length is < 2 or > 100) return "Name must be 2 to 100 characters.";
        if (Description?.Trim().Length > 500) return "Description can't be longer than 500 characters.";
        if (IconName?.Trim().Length > 50) return "Icon name can't be longer than 50 characters.";
        return null;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Categories";
        await RunBusyAsync(async () =>
        {
            _all = await admin.GetCategoriesAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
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
        var index = _all.ToList().FindIndex(c => c.CategoryId == saved.CategoryId);
        _all = index >= 0 ? _all.Select(c => c.CategoryId == saved.CategoryId ? saved : c).ToList() : [.. _all, saved];
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<AdminCategory> matches = _all;
        var text = SearchText?.Trim();
        if (!string.IsNullOrEmpty(text))
            matches = matches.Where(c => c.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                         (c.Description?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false));
        if (SelectedStatus == "Active") matches = matches.Where(c => c.IsActive);
        if (SelectedStatus == "Inactive") matches = matches.Where(c => !c.IsActive);
        _filtered = matches.ToList();
        _currentPage = 1;
        ShowPage();
    }

    private void ShowPage()
    {
        Categories.Clear();
        foreach (var category in _filtered.Skip((_currentPage - 1) * PageSize).Take(PageSize)) Categories.Add(category);
        IsEmpty = _filtered.Count == 0;
        OnPropertyChanged(nameof(ResultsSummary));
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

/// <summary>Predefined venues: add, edit, activate / deactivate (never deleted, events keep them).</summary>
public partial class AdminLocationsViewModel(IAdminService admin, IDialogService dialogs) : BaseViewModel
{
    private const int PageSize = 7;
    private IReadOnlyList<AdminLocation> _all = [];
    private IReadOnlyList<AdminLocation> _filtered = [];
    private int _currentPage = 1;
    public ObservableCollection<AdminLocation> Locations { get; } = [];
    public string ResultsSummary => _filtered.Count == 1 ? "1 venue" : $"{_filtered.Count} venues";
    public int CurrentPage => _currentPage;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)PageSize));
    public string PageLabel => $"Page {_currentPage} of {TotalPages}";
    public bool CanGoPrevious => _currentPage > 1;
    public bool CanGoNext => _currentPage < TotalPages;
    public IReadOnlyList<string> StatusOptions { get; } = ["All statuses", "Active", "Inactive"];

    [ObservableProperty] public partial string? SearchText { get; set; }
    [ObservableProperty] public partial string SelectedStatus { get; set; } = "All statuses";
    partial void OnSearchTextChanged(string? value) => ApplyFilter();
    partial void OnSelectedStatusChanged(string value) => ApplyFilter();

    [RelayCommand] private void PreviousPage() => SetPage(_currentPage - 1);
    [RelayCommand] private void NextPage() => SetPage(_currentPage + 1);

    private void SetPage(int page)
    {
        if (page < 1 || page > TotalPages || page == _currentPage) return;
        _currentPage = page;
        ShowPage();
    }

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
    [ObservableProperty] public partial bool IsRefreshing { get; set; }

    public string? Validate()
    {
        if (City.Trim().Length is < 2 or > 100) return "City must be 2 to 100 characters.";
        if (VenueName.Trim().Length is < 2 or > 150) return "Venue name must be 2 to 150 characters.";
        if (Address.Trim().Length is < 2 or > 300) return "Address must be 2 to 300 characters.";
        if (State?.Trim().Length > 100) return "State can't be longer than 100 characters.";
        return null;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "Venues";
        await RunBusyAsync(async () =>
        {
            _all = await admin.GetLocationsAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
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
        var index = _all.ToList().FindIndex(l => l.LocationId == saved.LocationId);
        _all = index >= 0 ? _all.Select(l => l.LocationId == saved.LocationId ? saved : l).ToList() : [.. _all, saved];
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<AdminLocation> matches = _all;
        var text = SearchText?.Trim();
        if (!string.IsNullOrEmpty(text))
            matches = matches.Where(l => l.VenueName.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                         l.City.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                                         (l.State?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false));
        if (SelectedStatus == "Active") matches = matches.Where(l => l.IsActive);
        if (SelectedStatus == "Inactive") matches = matches.Where(l => !l.IsActive);
        _filtered = matches.OrderBy(l => l.City).ThenBy(l => l.VenueName).ToList();
        _currentPage = 1;
        ShowPage();
    }

    private void ShowPage()
    {
        Locations.Clear();
        foreach (var location in _filtered.Skip((_currentPage - 1) * PageSize).Take(PageSize)) Locations.Add(location);
        IsEmpty = _filtered.Count == 0;
        OnPropertyChanged(nameof(ResultsSummary));
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }
}

/// <summary>Every event record (drafts, cancelled, past): feature on Home, edit, cancel or see attendees.</summary>
public partial class AdminEventsViewModel(IAdminService admin, INavigationService navigation, IDialogService dialogs) : BaseViewModel
{
    public const int PageSize = 7;
    private int _page;
    private bool _suppressStatusReload;

    public ObservableCollection<EventSummary> Events { get; } = [];
    public ObservableCollection<AdminVenueFilterOption> VenueOptions { get; } = [new(null, "All venues")];
    public int TotalCount { get; private set; }
    public int CurrentPage => _page;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public string PageLabel => $"Page {Math.Max(1, _page)} of {TotalPages}";
    public bool CanGoPrevious => _page > 1;
    public bool CanGoNext => _page < TotalPages;
    public string ResultsSummary => HasError && LastUpdatedAt is null
        ? "Events unavailable"
        : TotalCount == Events.Count ? Helpers.Plural.Of(TotalCount, "event") : $"Showing {Events.Count} of {TotalCount} events";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilterToggleLabel))]
    public partial bool IsFilterPanelVisible { get; set; }

    public string FilterToggleLabel => IsFilterPanelVisible ? "Hide filters" : "More filters";

    [ObservableProperty] public partial AdminVenueFilterOption? SelectedVenue { get; set; }
    [ObservableProperty] public partial bool UseStartDate { get; set; }
    [ObservableProperty] public partial bool UseEndDate { get; set; }
    [ObservableProperty] public partial DateTime StartDateFrom { get; set; } = DateTime.Today;
    [ObservableProperty] public partial DateTime StartDateTo { get; set; } = DateTime.Today;
    [ObservableProperty] public partial string? MinSeatsText { get; set; }
    [ObservableProperty] public partial string? MaxSeatsText { get; set; }

    private const string AllStatuses = "All statuses";

    /// <summary>"All statuses" plus each status.</summary>
    public IReadOnlyList<string> StatusOptions { get; } = [AllStatuses, .. Enum.GetNames<EventStatus>()];

    [ObservableProperty] public partial string? SearchText { get; set; }
    [ObservableProperty] public partial string SelectedStatus { get; set; } = AllStatuses;
    [ObservableProperty] public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool HasMore { get; set; }

    partial void OnSelectedStatusChanged(string value)
    {
        if (!_suppressStatusReload)
            LoadCommand.Execute(null);
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        Title = "All Events";
        await RunBusyAsync(async () =>
        {
            var locations = await admin.GetLocationsAsync();
            VenueOptions.Clear();
            VenueOptions.Add(new AdminVenueFilterOption(null, "All venues"));
            foreach (var location in locations.OrderBy(x => x.City).ThenBy(x => x.VenueName))
                VenueOptions.Add(new AdminVenueFilterOption(location.LocationId, location.DisplayName));
            SelectedVenue = VenueOptions[0];
            await LoadPageAsync(1);
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private void ToggleFilterPanel() => IsFilterPanelVisible = !IsFilterPanelVisible;

    [RelayCommand]
    private async Task ApplyFiltersAsync()
    {
        if (!TryGetSeatRange(out _, out _, out var error))
        {
            ErrorMessage = error;
            return;
        }
        if (UseStartDate && UseEndDate && StartDateFrom.Date > StartDateTo.Date)
        {
            ErrorMessage = "The start date must be on or before the end date.";
            return;
        }

        await RunBusyAsync(() => LoadPageAsync(1));
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        SearchText = null;
        _suppressStatusReload = true;
        SelectedStatus = AllStatuses;
        _suppressStatusReload = false;
        SelectedVenue = VenueOptions.FirstOrDefault();
        UseStartDate = false;
        UseEndDate = false;
        StartDateFrom = DateTime.Today;
        StartDateTo = DateTime.Today;
        MinSeatsText = null;
        MaxSeatsText = null;
        ErrorMessage = null;
        await RunBusyAsync(() => LoadPageAsync(1));
    }

    [RelayCommand]
    private Task PreviousPageAsync() => _page > 1 ? RunBusyAsync(() => LoadPageAsync(_page - 1)) : Task.CompletedTask;

    [RelayCommand]
    private Task NextPageAsync() => HasMore ? RunBusyAsync(() => LoadPageAsync(_page + 1)) : Task.CompletedTask;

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
        TryGetSeatRange(out var minSeats, out var maxSeats, out _);
        var result = await admin.GetEventsAsync(new AdminEventQuery
        {
            Keyword = string.IsNullOrWhiteSpace(SearchText) ? null : SearchText.Trim(),
            Status = status,
            LocationId = SelectedVenue?.LocationId,
            StartDateFrom = UseStartDate ? StartDateFrom.Date : null,
            StartDateTo = UseEndDate ? StartDateTo.Date : null,
            MinSeats = minSeats,
            MaxSeats = maxSeats,
            Page = page,
            PageSize = PageSize,
        });
        Events.Clear();
        foreach (var e in result.Items) Events.Add(e);
        TotalCount = result.TotalCount;
        _page = page;
        HasMore = result.HasNextPage;
        IsEmpty = Events.Count == 0;
        OnPropertyChanged(nameof(ResultsSummary));
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(TotalPages));
        OnPropertyChanged(nameof(PageLabel));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
    }

    private bool TryGetSeatRange(out int? minSeats, out int? maxSeats, out string? error)
    {
        minSeats = null;
        maxSeats = null;
        error = null;
        if (!string.IsNullOrWhiteSpace(MinSeatsText))
        {
            if (!int.TryParse(MinSeatsText, out var minimum) || minimum < 1)
            {
                error = "Minimum seats must be a positive whole number.";
                return false;
            }
            minSeats = minimum;
        }
        if (!string.IsNullOrWhiteSpace(MaxSeatsText))
        {
            if (!int.TryParse(MaxSeatsText, out var maximum) || maximum < 1)
            {
                error = "Maximum seats must be a positive whole number.";
                return false;
            }
            maxSeats = maximum;
        }
        if (minSeats is int min && maxSeats is int max && min > max)
        {
            error = "Minimum seats can't exceed maximum seats.";
            return false;
        }
        return true;
    }
}
