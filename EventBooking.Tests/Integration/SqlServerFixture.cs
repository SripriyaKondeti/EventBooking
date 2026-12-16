using EventBooking.Business.Services;
using EventBooking.Data.Context;
using EventBooking.Data.Interceptors;
using EventBooking.Data.Repositories;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Tests.Integration;

/// <summary>
/// Creates a throwaway SQL Server database with all migrations applied, and drops it after the tests.
/// Uses localhost with Windows authentication unless EVENTBOOKING_TEST_SQL is set
/// (a connection string without a Database name).
/// Skip these tests with: dotnet test --filter "Category!=Integration"
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly string _connectionString;

    public int OrganizerId { get; private set; }
    public int UserId { get; private set; }
    public int OtherUserId { get; private set; }

    public SqlServerFixture()
    {
        var server = Environment.GetEnvironmentVariable("EVENTBOOKING_TEST_SQL")
                     ?? "Server=localhost;Trusted_Connection=True;TrustServerCertificate=True";
        _connectionString = $"{server};Database=EventBookingTests_{Guid.NewGuid():N}";
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_connectionString)
            .AddInterceptors(new AuditInterceptor(TimeProvider.System))
            .Options);

    public BookingService CreateBookingService(AppDbContext context) =>
        new(new EventRepository(context), new BookingRepository(context), new NotificationRepository(context),
            new UnitOfWork(context), new BookingReferenceGenerator(), TimeProvider.System,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<BookingService>.Instance);

    public OrganizerService CreateOrganizerService(AppDbContext context) =>
        new(new EventRepository(context), new BookingRepository(context), new LookupRepository(context),
            new NotificationRepository(context), new UnitOfWork(context),
            NSubstitute.Substitute.For<EventBooking.Business.Images.IEventImageStore>(), TimeProvider.System,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<OrganizerService>.Instance);

    /// <summary>Inserts an event directly. Times are relative to now (UTC).</summary>
    public async Task<Event> AddEventAsync(
        string title,
        EventStatus status = EventStatus.Published,
        int startsInDays = 10,
        int capacity = 100,
        decimal fee = 250m,
        int locationId = 1)
    {
        await using var context = CreateContext();
        var start = DateTime.UtcNow.AddDays(startsInDays);
        var ev = new Event
        {
            Title = title,
            Description = "Integration test event",
            CategoryId = 1,
            LocationId = locationId,
            OrganizerId = OrganizerId,
            StartDateTime = start,
            EndDateTime = start.AddHours(4),
            Capacity = capacity,
            Fee = fee,
            Status = status,
            CancelledAt = status == EventStatus.Cancelled ? DateTime.UtcNow : null,
        };
        context.Events.Add(ev);
        await context.SaveChangesAsync();
        return ev;
    }

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();
        await context.Database.MigrateAsync();

        var organizer = NewUser("Org Anizer", "organizer@example.com", UserRole.Organizer);
        var user = NewUser("Priya", "priya@example.com", UserRole.User);
        var other = NewUser("Ravi", "ravi@example.com", UserRole.User);
        context.Users.AddRange(organizer, user, other);
        await context.SaveChangesAsync();

        OrganizerId = organizer.UserId;
        UserId = user.UserId;
        OtherUserId = other.UserId;
    }

    public async Task DisposeAsync()
    {
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }

    private static User NewUser(string name, string email, UserRole role) => new()
    {
        FullName = name,
        Email = email,
        PasswordHash = "not-a-real-hash",
        RoleId = (int)role,
    };
}

[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SqlServer";
}
