using EventBooking.Business.Auth;
using EventBooking.Business.Interfaces;
using EventBooking.Business.Services;
using EventBooking.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EventBooking.Business;

public static class DependencyInjection
{
    /// Registers the Business layer services (Interfaces/ -> Services/).
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services)
    {
        // Services read "now" from TimeProvider so tests can control the clock.
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IBookingReferenceGenerator, BookingReferenceGenerator>();

        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IBookingService, BookingService>();
        services.AddScoped<IOrganizerService, OrganizerService>();
        services.AddScoped<INotificationService, NotificationService>();
        // IEventImageStore (where banner files live) is registered by the API.

        // Auth. IAccessTokenIssuer (the JWT part) is registered by the API, which owns the signing key.
        // PasswordHasher = PBKDF2 with a random salt per password.
        services.AddOptions<AuthOptions>();
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IAdminCatalogService, AdminCatalogService>();

        return services;
    }
}
