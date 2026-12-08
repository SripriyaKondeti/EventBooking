using EventBooking.Business.Interfaces;
using EventBooking.Business.Services;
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

        return services;
    }
}
