using EventBooking.Mobile.Services;
using EventBooking.Mobile.ViewModels;
using EventBooking.Mobile.Views;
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

        builder.Services
            .AddAppServices()
            .AddViewModels()
            .AddViews();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    private static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddSingleton<AppShell>();
        services.AddSingleton<INavigationService, ShellNavigationService>();
        services.AddSingleton<IDialogService, ShellDialogService>();
        // IAuthService, IEventService, IBookingService and IOrganizerService are registered
        // with their HTTP implementations in the API client task.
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
        return services;
    }

    private static IServiceCollection AddViews(this IServiceCollection services)
    {
        services.AddTransient<HomePage>();
        return services;
    }
}
