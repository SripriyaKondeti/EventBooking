using EventBooking.Data.Repositories;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.Extensions.Logging;
using Location = EventBooking.Models.Entities.Location;

namespace EventBooking.Tests.Business;

/// A clock that always returns the same time, so date rules are testable.
internal sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
}

/// Runs transactions inline and counts saves; can be told to throw on save.
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }
    public int TransactionCount { get; private set; }
    public Exception? ThrowOnSave { get; set; }

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (ThrowOnSave is { } ex) throw ex;
        SaveCount++;
        return Task.FromResult(1);
    }

    public Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct = default)
    {
        TransactionCount++;
        return operation(ct);
    }
}

/// Keeps every log line so tests can check what was (and wasn't) logged.
internal sealed class ListLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => Entries.Add((logLevel, formatter(state, exception)));
}

internal static class Build
{
    public static readonly DateTime Now = new(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc);

    public const int OrganizerId = 2;
    public const int UserId = 3;
    public const int OtherUserId = 4;
    public const int AdminId = 1;

    public static Event Event(
        int id = 7,
        int organizerId = OrganizerId,
        EventStatus status = EventStatus.Published,
        int startsInDays = 10,
        int capacity = 100,
        int bookedSeats = 0,
        decimal fee = 250m) => new()
    {
        EventId = id,
        Title = "Tech Summit",
        Description = "A full day of technology talks.",
        CategoryId = 1,
        Category = new Category { CategoryId = 1, Name = "Technology" },
        LocationId = 1,
        Location = new Location { LocationId = 1, City = "Hyderabad", VenueName = "HITEX Exhibition Centre", Address = "Kondapur" },
        OrganizerId = organizerId,
        Organizer = new User { UserId = organizerId, FullName = "Org Anizer", Email = "org@example.com" },
        StartDateTime = Now.AddDays(startsInDays),
        EndDateTime = Now.AddDays(startsInDays).AddHours(6),
        Capacity = capacity,
        BookedSeats = bookedSeats,
        Fee = fee,
        Status = status,
        RowVersion = [0, 0, 0, 0, 0, 0, 7, 209],
    };

    public static Booking Booking(
        Event ev,
        int id = 11,
        int userId = UserId,
        int seats = 2,
        BookingStatus status = BookingStatus.Confirmed) => new()
    {
        BookingId = id,
        BookingReference = $"EB-261208-REF{id:000}",
        UserId = userId,
        User = new User { UserId = userId, FullName = $"User {userId}", Email = $"user{userId}@example.com" },
        EventId = ev.EventId,
        Event = ev,
        Status = status,
        BookedAt = Now.AddDays(-1),
        CancelledAt = status == BookingStatus.Cancelled ? Now.AddHours(-1) : null,
        BookingDetail = new BookingDetail
        {
            SeatCount = seats,
            UnitPrice = ev.Fee,
            TotalAmount = seats * ev.Fee,
        },
    };
}
