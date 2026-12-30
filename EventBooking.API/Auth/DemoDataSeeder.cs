using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.API.Auth;

public static class DemoDataSeeder
{
    private const string OrganizerEmail = "organizer@eventbooking.local";
    private const string SaiEmail = "sai@eventbooking.local";
    private const string AdminEmail = "demo-admin@eventbooking.local";
    private const string UserEmail = "demo-user@eventbooking.local";

    public static async Task SeedDemoDataAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoDataSeeder));

        var organizer = await EnsureOrganizerAsync(db, passwordHasher,
            OrganizerEmail, "Event Organizer", "Organizer@123");
        var sai = await EnsureOrganizerAsync(db, passwordHasher,
            SaiEmail, "Sai Kumar", "Sai@123");
        await EnsureUserAsync(db, passwordHasher,
            AdminEmail, "Demo Administrator", "Admin@123", UserRole.Admin);
        await EnsureUserAsync(db, passwordHasher,
            UserEmail, "Demo User", "User@123", UserRole.User);

        var seedEvents = new[]
        {
            Event(
                "Midnight Glow New Year's Bash",
                "Welcome 2027 with live music, a DJ countdown, rooftop views and a spectacular midnight celebration.",
                "https://images.unsplash.com/photo-1467810563316-b5476525c0f9?auto=format&fit=crop&w=1200&q=80",
                2, 2, organizer.UserId,
                2026, 12, 31, 20, 0, 2027, 1, 1, 1, 0,
                800, 1499m, true),
            Event(
                "AI and Cloud Technology Summit",
                "A full-day summit featuring practical AI, cloud architecture and engineering talks.",
                "https://images.unsplash.com/photo-1505373877841-8d25f7d46678?auto=format&fit=crop&w=1200&q=80",
                1, 4, organizer.UserId,
                2027, 2, 13, 9, 30, 2027, 2, 13, 17, 30,
                600, 799m, true),
            Event(
                "Hyderabad Street Food and Music Night",
                "Explore regional street food, local artists and an open-air live music stage.",
                "https://images.unsplash.com/photo-1524368535928-5b5e00ddc76b?auto=format&fit=crop&w=1200&q=80",
                2, 1, organizer.UserId,
                2027, 2, 20, 18, 0, 2027, 2, 20, 23, 0,
                700, 499m, false),
            Event(
                "Valentine's Acoustic Evening",
                "An intimate evening of acoustic music, candlelit tables and romantic performances.",
                "https://images.unsplash.com/photo-1516280440614-37939bbacd81?auto=format&fit=crop&w=1200&q=80",
                2, 5, sai.UserId,
                2027, 2, 14, 18, 30, 2027, 2, 14, 21, 30,
                300, 999m, true),
            Event(
                "Charminar Sunrise Marathon",
                "A scenic 10K run through Hyderabad, with route support, medals and post-race refreshments.",
                "https://images.unsplash.com/photo-1552674605-db6ffd4facb5?auto=format&fit=crop&w=1200&q=80",
                3, 1, sai.UserId,
                2027, 2, 21, 6, 0, 2027, 2, 21, 10, 0,
                1000, 599m, true),
            Event(
                "Future Founders Business Expo",
                "Meet startup founders, investors and industry leaders across pitches, panels and networking.",
                "https://images.unsplash.com/photo-1556761175-b413da4baf72?auto=format&fit=crop&w=1200&q=80",
                5, 6, sai.UserId,
                2027, 2, 27, 10, 0, 2027, 2, 27, 18, 0,
                500, 699m, false),
        };

        foreach (var seedEvent in seedEvents)
        {
            if (!await db.Events.AnyAsync(e => e.Title == seedEvent.Title))
                db.Events.Add(seedEvent);
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded demo organizers, an administrator, a user, and {Count} upcoming events.", seedEvents.Length);
    }

    private static async Task EnsureUserAsync(
        AppDbContext db,
        IPasswordHasher<User> passwordHasher,
        string email,
        string fullName,
        string password,
        UserRole role)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user is null)
        {
            user = new User
            {
                FullName = fullName,
                Email = normalizedEmail,
                RoleId = (int)role,
                IsActive = true,
                CreatedAt = new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc),
            };
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return;
        }

        if (user.RoleId != (int)role)
        {
            user.RoleId = (int)role;
            await db.SaveChangesAsync();
        }
    }

    private static async Task<User> EnsureOrganizerAsync(
        AppDbContext db,
        IPasswordHasher<User> passwordHasher,
        string email,
        string fullName,
        string password)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user is null)
        {
            user = new User
            {
                FullName = fullName,
                Email = normalizedEmail,
                RoleId = (int)UserRole.Organizer,
                IsActive = true,
                CreatedAt = new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc),
            };
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return user;
        }

        if (user.RoleId != (int)UserRole.Organizer)
        {
            user.RoleId = (int)UserRole.Organizer;
            await db.SaveChangesAsync();
        }

        return user;
    }

    // The seed times are local times in India (IST, UTC+05:30, no daylight saving).
    // Events are stored in UTC, so convert them here.
    private static readonly TimeSpan IndiaOffset = new(5, 30, 0);

    private static DateTime IndiaTimeToUtc(int year, int month, int day, int hour, int minute) =>
        new DateTimeOffset(year, month, day, hour, minute, 0, IndiaOffset).UtcDateTime;

    private static Event Event(
        string title,
        string description,
        string imageUrl,
        int categoryId,
        int locationId,
        int organizerId,
        int sy, int sm, int sd, int sh, int smin,
        int ey, int em, int ed, int eh, int emin,
        int capacity,
        decimal fee,
        bool isFeatured)
    {
        return new Event
        {
            Title = title,
            Description = description,
            BannerImageUrl = imageUrl,
            CategoryId = categoryId,
            LocationId = locationId,
            OrganizerId = organizerId,
            StartDateTime = IndiaTimeToUtc(sy, sm, sd, sh, smin),
            EndDateTime = IndiaTimeToUtc(ey, em, ed, eh, emin),
            Capacity = capacity,
            BookedSeats = 0,
            Fee = fee,
            Status = EventStatus.Published,
            IsFeatured = isFeatured,
            CreatedAt = new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc),
        };
    }
}
