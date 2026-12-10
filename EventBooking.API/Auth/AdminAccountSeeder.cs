using EventBooking.Business.Auth;
using EventBooking.Business.Interfaces;
using Microsoft.Extensions.Options;

namespace EventBooking.API.Auth;

public static class AdminAccountSeeder
{
    /// <summary>
    /// Creates the first admin from the "AdminAccount" settings if no admin exists yet.
    /// The password comes from user secrets or an environment variable, never from source control.
    /// </summary>
    public static async Task SeedAdminAccountAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AdminAccountOptions>>().Value;
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AdminAccountSeeder));

        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            logger.LogWarning("AdminAccount:Email or AdminAccount:Password is not set; no admin account is created.");
            return;
        }

        var created = await scope.ServiceProvider.GetRequiredService<IAdminService>().EnsureAdminAccountAsync(options);
        if (created)
            logger.LogInformation("Created the admin account {Email}.", options.Email);
    }
}
