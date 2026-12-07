using Microsoft.Extensions.DependencyInjection;

namespace EventBooking.Business;

public static class DependencyInjection
{
    /// Registers the Business layer services (Interfaces/ -> Services/) as they are added.
    public static IServiceCollection AddBusinessLayer(this IServiceCollection services)
    {
        return services;
    }
}
