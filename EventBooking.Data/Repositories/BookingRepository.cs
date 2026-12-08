using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Repositories;

public sealed class BookingRepository(AppDbContext context) : IBookingRepository
{
    private IQueryable<Booking> WithEventAndDetail(IQueryable<Booking> bookings) =>
        bookings
            .Include(b => b.Event).ThenInclude(e => e.Location)
            .Include(b => b.BookingDetail);

    public Task<Booking?> GetDetailsAsync(int bookingId, CancellationToken ct = default) =>
        WithEventAndDetail(context.Bookings.AsNoTracking())
            .FirstOrDefaultAsync(b => b.BookingId == bookingId, ct);

    public Task<Booking?> GetForUpdateAsync(int bookingId, CancellationToken ct = default) =>
        WithEventAndDetail(context.Bookings)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId, ct);

    public async Task<IReadOnlyList<Booking>> GetByUserAsync(int userId, CancellationToken ct = default) =>
        await WithEventAndDetail(context.Bookings.AsNoTracking())
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.Event.StartDateTime)
            .ThenByDescending(b => b.BookingId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> GetByEventAsync(int eventId, CancellationToken ct = default) =>
        await context.Bookings
            .AsNoTracking()
            .Include(b => b.User)
            .Include(b => b.BookingDetail)
            .Where(b => b.EventId == eventId)
            .OrderBy(b => b.Status)
            .ThenByDescending(b => b.BookedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Booking>> GetConfirmedForUpdateByEventAsync(int eventId, CancellationToken ct = default) =>
        await context.Bookings
            .Include(b => b.BookingDetail)
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<int>> GetConfirmedUserIdsAsync(int eventId, CancellationToken ct = default) =>
        await context.Bookings
            .Where(b => b.EventId == eventId && b.Status == BookingStatus.Confirmed)
            .Select(b => b.UserId)
            .Distinct()
            .ToListAsync(ct);

    public Task<bool> HasActiveBookingAsync(int userId, int eventId, CancellationToken ct = default) =>
        context.Bookings.AnyAsync(
            b => b.UserId == userId && b.EventId == eventId && b.Status == BookingStatus.Confirmed, ct);

    public Task<bool> ReferenceExistsAsync(string bookingReference, CancellationToken ct = default) =>
        context.Bookings.AnyAsync(b => b.BookingReference == bookingReference, ct);

    public async Task<OrganizerBookingTotals> GetOrganizerTotalsAsync(int organizerId, CancellationToken ct = default)
    {
        var totals = await context.Bookings
            .Where(b => b.Event.OrganizerId == organizerId && b.Status == BookingStatus.Confirmed)
            .GroupBy(_ => 1)
            .Select(g => new OrganizerBookingTotals(
                g.Count(),
                g.Sum(b => b.BookingDetail.SeatCount),
                g.Sum(b => b.BookingDetail.TotalAmount)))
            .FirstOrDefaultAsync(ct);

        // No confirmed bookings yet: GROUP BY returns no row.
        return totals ?? new OrganizerBookingTotals(0, 0, 0m);
    }

    public void Add(Booking booking) => context.Bookings.Add(booking);
}
