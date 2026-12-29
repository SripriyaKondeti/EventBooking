using EventBooking.Business.Common;
using EventBooking.Business.Exceptions;
using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Tests.Integration;

/// End-to-end through the real services, repositories and SQL Server constraints.
[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public class BookingFlowIntegrationTests(SqlServerFixture db)
{
    private Actor User => new(db.UserId, UserRole.User);
    private Actor Organizer => new(db.OrganizerId, UserRole.Organizer);

    [Fact]
    public async Task Book_cancel_and_rebook()
    {
        var ev = await db.AddEventAsync("Flow test", capacity: 50, fee: 199.50m);

        // Book 3 seats.
        BookingDetailsDto booking;
        await using (var context = db.CreateContext())
        {
            booking = await db.CreateBookingService(context)
                .CreateAsync(User, new CreateBookingRequest { EventId = ev.EventId, SeatCount = 3 });
        }

        Assert.Matches(@"^EB-\d{6}-[A-Z2-9]{6}$", booking.BookingReference);
        Assert.Equal(598.50m, booking.TotalAmount); // computed by SQL Server
        await AssertBookedSeatsAsync(ev.EventId, 3);

        await using (var context = db.CreateContext())
        {
            Assert.True(await context.Notifications.AnyAsync(n =>
                n.BookingId == booking.BookingId && n.Type == NotificationType.BookingConfirmed));

            // A second active booking for the same event is refused, and no seats are taken.
            await Assert.ThrowsAsync<ConflictException>(() => db.CreateBookingService(context)
                .CreateAsync(User, new CreateBookingRequest { EventId = ev.EventId, SeatCount = 1 }));
        }
        await AssertBookedSeatsAsync(ev.EventId, 3);

        // Cancel: seats come back.
        await using (var context = db.CreateContext())
        {
            var cancelled = await db.CreateBookingService(context)
                .CancelAsync(booking.BookingId, User, new CancelBookingRequest { Reason = "Plans changed" });
            Assert.Equal(BookingDisplayStatus.Cancelled, cancelled.DisplayStatus);
        }
        await AssertBookedSeatsAsync(ev.EventId, 0);

        // Rebooking after a cancellation is allowed (the unique index only covers confirmed bookings).
        await using (var context = db.CreateContext())
        {
            var rebooked = await db.CreateBookingService(context)
                .CreateAsync(User, new CreateBookingRequest { EventId = ev.EventId, SeatCount = 1 });
            Assert.NotEqual(booking.BookingReference, rebooked.BookingReference);
        }
        await AssertBookedSeatsAsync(ev.EventId, 1);
    }

    [Fact]
    public async Task Booking_more_seats_than_are_left_is_refused_and_changes_nothing()
    {
        var ev = await db.AddEventAsync("Few seats", capacity: 4);

        await using var context = db.CreateContext();
        var ex = await Assert.ThrowsAsync<ConflictException>(() => db.CreateBookingService(context)
            .CreateAsync(User, new CreateBookingRequest { EventId = ev.EventId, SeatCount = 5 }));

        Assert.Contains("Only 4 seats available", ex.Message);
        await AssertBookedSeatsAsync(ev.EventId, 0);
        Assert.False(await context.Bookings.AnyAsync(b => b.EventId == ev.EventId));
    }

    [Fact]
    public async Task Cancelling_an_event_cancels_its_bookings()
    {
        var ev = await db.AddEventAsync("Event to cancel", capacity: 20);
        await using (var context = db.CreateContext())
        {
            await db.CreateBookingService(context)
                .CreateAsync(User, new CreateBookingRequest { EventId = ev.EventId, SeatCount = 2 });
            await db.CreateBookingService(context)
                .CreateAsync(new Actor(db.OtherUserId, UserRole.User), new CreateBookingRequest { EventId = ev.EventId, SeatCount = 3 });
        }
        await AssertBookedSeatsAsync(ev.EventId, 5);

        await using (var context = db.CreateContext())
        {
            await db.CreateOrganizerService(context)
                .CancelEventAsync(ev.EventId, Organizer, new CancelEventRequest { Reason = "Venue flooded" });
        }

        await using var check = db.CreateContext();
        var saved = await check.Events.SingleAsync(e => e.EventId == ev.EventId);
        Assert.Equal(EventStatus.Cancelled, saved.Status);
        Assert.Equal(0, saved.BookedSeats);
        Assert.All(await check.Bookings.Where(b => b.EventId == ev.EventId).ToListAsync(),
            b => Assert.Equal(BookingStatus.Cancelled, b.Status));
        Assert.Equal(2, await check.Notifications.CountAsync(n =>
            n.EventId == ev.EventId && n.Type == NotificationType.EventCancelled));
    }

    [Fact]
    public async Task Organizer_creates_and_edits_an_event_with_concurrency_check()
    {
        var start = DateTime.UtcNow.AddDays(30);
        EventDetailsDto created;
        await using (var context = db.CreateContext())
        {
            created = await db.CreateOrganizerService(context).CreateEventAsync(Organizer, new CreateEventRequest
            {
                Title = "Created by organizer",
                Description = "Integration test for create and update.",
                CategoryId = 2,
                LocationId = 3,
                StartDateTime = start,
                EndDateTime = start.AddHours(3),
                Capacity = 80,
                Fee = 0,
                Publish = true,
            });
        }
        Assert.Equal("Bengaluru", created.Location.City);
        Assert.Equal("Org Anizer", created.OrganizerName);

        UpdateEventRequest Edit(string rowVersion, int capacity) => new()
        {
            Title = created.Title, Description = created.Description,
            CategoryId = 2, LocationId = 3,
            StartDateTime = start, EndDateTime = start.AddHours(3),
            Capacity = capacity, Fee = 0, Publish = true, RowVersion = rowVersion,
        };

        // First edit with the current row version succeeds.
        await using (var context = db.CreateContext())
        {
            var updated = await db.CreateOrganizerService(context)
                .UpdateEventAsync(created.EventId, Organizer, Edit(created.RowVersion, 120));
            Assert.Equal(120, updated.Capacity);
            Assert.NotEqual(created.RowVersion, updated.RowVersion);
        }

        // A second edit that still carries the old row version is refused.
        await using (var context = db.CreateContext())
        {
            await Assert.ThrowsAsync<ConflictException>(() => db.CreateOrganizerService(context)
                .UpdateEventAsync(created.EventId, Organizer, Edit(created.RowVersion, 60)));
        }
    }

    private async Task AssertBookedSeatsAsync(int eventId, int expected)
    {
        await using var context = db.CreateContext();
        Assert.Equal(expected, (await context.Events.SingleAsync(e => e.EventId == eventId)).BookedSeats);
    }
}
