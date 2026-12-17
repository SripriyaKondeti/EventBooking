using System.Reflection;
using EventBooking.Mobile.Controls;
using EventBooking.Mobile.Converters;
using EventBooking.Mobile.Services;
using EventBooking.Mobile.Services.Api;
using EventBooking.Mobile.Services.Auth;
using EventBooking.Mobile.ViewModels;
using EventBooking.Mobile.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EventBooking.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // appsettings.json is embedded in the app; it holds the API address (no secrets).
        using (var settings = Assembly.GetExecutingAssembly().GetManifestResourceStream("EventBooking.Mobile.appsettings.json"))
        {
            if (settings is not null) builder.Configuration.AddJsonStream(settings);
        }

        MenuButton.ConfigureHandler();
        InputHandlers.Configure();

        builder.Services
            .AddApi(builder.Configuration)
            .AddAppServices()
            .AddViewModels()
            .AddViews();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(ApiOptions.SectionName).Get<ApiOptions>() ?? new ApiOptions();

        // Desktop development: point the app at another API without rebuilding.
        if (Environment.GetEnvironmentVariable("EVENTBOOKING_API_BASEURL") is { Length: > 0 } overrideUrl)
            options.BaseUrl = options.AndroidBaseUrl = overrideUrl;
        var baseUri = options.ResolveBaseUri(DeviceInfo.Platform == DevicePlatform.Android);
        var timeout = TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 5, 120));
        ImageUrlConverter.ApiBaseUri = baseUri;

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(SecureStorage.Default);
        services.AddSingleton<ITokenStore, SecureTokenStore>();

        // The refresh call has its own client without AuthHeaderHandler, so it can't loop.
        services.AddSingleton<ITokenRefresher>(sp => new TokenRefresher(
            sp.GetRequiredService<ITokenStore>(),
            new HttpClient { BaseAddress = baseUri, Timeout = timeout },
            sp.GetRequiredService<TimeProvider>()));

        services.AddTransient<AuthHeaderHandler>();
        services.AddHttpClient<IApiClient, ApiClient>(http =>
            {
                http.BaseAddress = baseUri;
                http.Timeout = timeout;
            })
            .AddHttpMessageHandler<AuthHeaderHandler>();

        return services;
    }

    private static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddSingleton<INavigationService, ShellNavigationService>();
        services.AddSingleton<IDialogService, ShellDialogService>();
        services.AddSingleton<IFilePickerService, MauiFilePickerService>();

        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IEventService, EventService>();
        services.AddSingleton<IBookingService, BookingService>();
        services.AddSingleton<IOrganizerService, OrganizerService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IAdminService, AdminService>();

        services.AddSingleton(_ => new AppDetails(
            $"{AppInfo.VersionString} ({AppInfo.BuildString})",
            // Many models already start with the maker's name ("HP ProDesk").
            DeviceInfo.Model.StartsWith(DeviceInfo.Manufacturer, StringComparison.OrdinalIgnoreCase)
                ? DeviceInfo.Model
                : $"{DeviceInfo.Manufacturer} {DeviceInfo.Model}".Trim(),
            $"{(DeviceInfo.Platform == DevicePlatform.WinUI ? "Windows" : DeviceInfo.Platform)} {DeviceInfo.VersionString}"));

        services.AddSingleton<AppShellViewModel>();
        services.AddSingleton<AccountMenuViewModel>();
        services.AddSingleton<NotificationBellViewModel>();
        services.AddSingleton<AppShell>();
        return services;
    }

    private static IServiceCollection AddViewModels(this IServiceCollection services)
    {
        services.AddTransient<HomeViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<ExploreViewModel>();
        services.AddTransient<EventDetailsViewModel>();
        services.AddTransient<BookingViewModel>();
        services.AddTransient<BookingConfirmationViewModel>();
        services.AddTransient<MyBookingsViewModel>();
        services.AddTransient<BookingDetailsViewModel>();
        services.AddTransient<OrganizerDashboardViewModel>();
        services.AddTransient<EventEditorViewModel>();
        services.AddTransient<AttendeesViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ChangePasswordViewModel>();
        services.AddTransient<NotificationsViewModel>();
        services.AddTransient<AdminDashboardViewModel>();
        services.AddTransient<AdminUsersViewModel>();
        services.AddTransient<AdminCategoriesViewModel>();
        services.AddTransient<AdminLocationsViewModel>();
        services.AddTransient<AdminEventsViewModel>();
        return services;
    }

    private static IServiceCollection AddViews(this IServiceCollection services)
    {
        services.AddTransient<StartupPage>();
        services.AddTransient<LoginPage>();
        services.AddTransient<RegisterPage>();
        services.AddTransient<HomePage>();
        services.AddTransient<ExplorePage>();
        services.AddTransient<EventDetailsPage>();
        services.AddTransient<BookingPage>();
        services.AddTransient<BookingConfirmationPage>();
        services.AddTransient<MyBookingsPage>();
        services.AddTransient<BookingDetailsPage>();
        services.AddTransient<OrganizerDashboardPage>();
        services.AddTransient<EventEditorPage>();
        services.AddTransient<AttendeesPage>();
        services.AddTransient<ProfilePage>();
        services.AddTransient<SettingsPage>();
        services.AddTransient<ChangePasswordPage>();
        services.AddTransient<NotificationsPage>();
        services.AddTransient<AdminDashboardPage>();
        services.AddTransient<AdminUsersPage>();
        services.AddTransient<AdminCategoriesPage>();
        services.AddTransient<AdminLocationsPage>();
        services.AddTransient<AdminEventsPage>();
        return services;
    }
}
