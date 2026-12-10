using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EventBooking.Data.Context;
using EventBooking.Models.DTOs.Admin;
using EventBooking.Models.DTOs.Auth;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Tests.Api;

/// <summary>
/// Runs the real API in memory against a throwaway SQL Server database (all migrations applied),
/// with test-only JWT and admin settings. Uses localhost unless EVENTBOOKING_TEST_SQL is set.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SigningKey = "api-tests-signing-key-0123456789-abcdefghijklmnopqrstuvwxyz";
    public const string Issuer = "EventBooking.API";
    public const string Audience = "EventBooking.Mobile";
    public const string AdminEmail = "admin@apitests.local";
    public const string AdminPassword = "Api-Tests-Admin-Pass-1";
    public const string Password = "Passw0rd!";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _connectionString;

    /// <summary>Uploaded banners go to a temp folder, not into the API project.</summary>
    public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), $"EventBookingApiTests_{Guid.NewGuid():N}");

    public ApiFactory()
    {
        var server = Environment.GetEnvironmentVariable("EVENTBOOKING_TEST_SQL")
                     ?? "Server=localhost;Trusted_Connection=True;TrustServerCertificate=True";
        _connectionString = $"{server};Database=EventBookingApiTests_{Guid.NewGuid():N}";
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development"); // so /openapi/v1.json is mapped
        builder.UseSetting("ConnectionStrings:EventBookingDb", _connectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Jwt:Issuer", Issuer);
        builder.UseSetting("Jwt:Audience", Audience);
        builder.UseSetting("AdminAccount:Email", AdminEmail);
        builder.UseSetting("AdminAccount:Password", AdminPassword);
        builder.UseSetting("Uploads:Path", UploadsPath);
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    public AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options);

    public async Task InitializeAsync()
    {
        await using var context = CreateDbContext();
        await context.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await using var context = CreateDbContext();
        await context.Database.EnsureDeletedAsync();
        if (Directory.Exists(UploadsPath))
            Directory.Delete(UploadsPath, recursive: true);
    }

    // ---- Helpers shared by the API tests ----

    public HttpClient Anonymous() => CreateClient();

    public HttpClient As(string accessToken)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public HttpClient As(AuthResponse auth) => As(auth.AccessToken);

    public static string UniqueEmail(string prefix = "user") => $"{prefix}.{Guid.NewGuid():N}@example.com";

    public async Task<AuthResponse> RegisterAsync(string prefix = "user")
    {
        var response = await Anonymous().PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            FullName = $"Test {prefix}",
            Email = UniqueEmail(prefix),
            Password = Password,
        }, Json);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
    }

    public Task<AuthResponse> LoginAdminAsync() => LoginAsync(AdminEmail, AdminPassword);

    public async Task<AuthResponse> LoginAsync(string email, string password = Password)
    {
        var response = await Anonymous().PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest { Email = email, Password = password }, Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
    }

    /// <summary>Registers a user, has the admin promote it to Organizer, and logs in again for a token with the new role.</summary>
    public async Task<AuthResponse> CreateOrganizerAsync()
    {
        var registered = await RegisterAsync("organizer");
        var admin = await LoginAdminAsync();
        var promote = await As(admin).PutAsJsonAsync($"/api/v1/admin/users/{registered.User.UserId}/role",
            new ChangeUserRoleRequest { Role = UserRole.Organizer }, Json);
        promote.EnsureSuccessStatusCode();
        return await LoginAsync(registered.User.Email);
    }

    public static CreateEventRequest NewEvent(int capacity = 50, bool publish = true, decimal fee = 100m)
    {
        var start = DateTime.UtcNow.AddDays(14);
        return new CreateEventRequest
        {
            Title = "API test event",
            Description = "Created by the API tests.",
            CategoryId = 1,
            LocationId = 1,
            StartDateTime = start,
            EndDateTime = start.AddHours(3),
            Capacity = capacity,
            Fee = fee,
            Publish = publish,
        };
    }

    public async Task<EventDetailsDto> CreateEventAsync(AuthResponse organizer, int capacity = 50, bool publish = true)
    {
        var response = await As(organizer).PostAsJsonAsync("/api/v1/organizer/events", NewEvent(capacity, publish), Json);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<EventDetailsDto>(Json))!;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
