using EventBooking.Models.DTOs.Bookings;
using EventBooking.Models.DTOs.Events;
using EventBooking.Models.DTOs.Lookups;
using EventBooking.Models.DTOs.Organizer;
using EventBooking.Models.Entities;
using EventBooking.Models.Enums;

namespace EventBooking.Business.Mapping;

/// <summary>
/// Entity → DTO conversions. Values that are not stored ("Completed", "Upcoming", "can be booked",
/// "can be cancelled") are worked out here from the dates, using the request's <c>now</c>.
/// </summary>
internal static class DtoMappings
{
    public static CategoryDto ToDto(this Category c) =>
        new(c.CategoryId, c.Name, c.Description, c.IconName);

    public static LocationDto ToDto(this Location l) =>
        new(l.LocationId, l.City, l.VenueName, l.Address, l.State);

    public static CategoryBookingStatsDto ToDto(this Data.Repositories.CategoryBookingStats s) =>
        new(s.CategoryId, s.CategoryName, s.Events, s.ConfirmedBookings, s.SeatsBooked, s.Revenue);

    public static int AvailableSeats(this Event e) => e.Capacity - e.BookedSeats;

    public static bool IsCompleted(this Event e, DateTime now) => e.EndDateTime <= now;

    public static bool IsBookable(this Event e, DateTime now) =>
        e.Status == EventStatus.Published && e.StartDateTime > now && e.AvailableSeats() > 0;

    public static EventSummaryDto ToSummaryDto(this Event e, DateTime now) => new(
        e.EventId,
        e.Title,
        e.BannerImageUrl,
        e.Category.Name,
        e.Location.City,
        e.Location.VenueName,
        e.StartDateTime,
        e.EndDateTime,
        e.Fee,
        e.Capacity,
        e.AvailableSeats(),
        e.Status,
        e.IsFeatured,
        e.IsCompleted(now));

    public static EventDetailsDto ToDetailsDto(this Event e, DateTime now) => new(
        e.EventId,
        e.Title,
        e.Description,
        e.BannerImageUrl,
        e.Category.ToDto(),
        e.Location.ToDto(),
        e.OrganizerId,
        e.Organizer.FullName,
        e.StartDateTime,
        e.EndDateTime,
        e.Capacity,
        e.BookedSeats,
        e.AvailableSeats(),
        e.Fee,
        e.Status,
        e.IsFeatured,
        e.IsCompleted(now),
        e.IsBookable(now),
        e.CancellationReason,
        Convert.ToBase64String(e.RowVersion));

    public static BookingDisplayStatus DisplayStatus(this Booking b, Event ev, DateTime now) =>
        b.Status == BookingStatus.Cancelled ? BookingDisplayStatus.Cancelled
        : ev.EndDateTime > now ? BookingDisplayStatus.Upcoming
        : BookingDisplayStatus.Completed;

    /// <summary>Cancelling is allowed while the booking is confirmed and the event has not started.</summary>
    public static bool CanCancel(this Booking b, Event ev, DateTime now) =>
        b.Status == BookingStatus.Confirmed && ev.StartDateTime > now;

    public static BookingSummaryDto ToSummaryDto(this Booking b, DateTime now) => new(
        b.BookingId,
        b.BookingReference,
        b.EventId,
        b.Event.Title,
        b.Event.BannerImageUrl,
        b.Event.Location.City,
        b.Event.Location.VenueName,
        b.Event.StartDateTime,
        b.BookingDetail.SeatCount,
        b.BookingDetail.TotalAmount,
        b.Status,
        b.DisplayStatus(b.Event, now));

    public static BookingDetailsDto ToDetailsDto(this Booking b, DateTime now) => b.ToDetailsDto(b.Event, now);

    /// <summary>Use when the event was loaded separately from the booking (e.g. right after creating it).</summary>
    public static BookingDetailsDto ToDetailsDto(this Booking b, Event ev, DateTime now) => new(
        b.BookingId,
        b.BookingReference,
        ev.EventId,
        ev.Title,
        ev.BannerImageUrl,
        ev.Location.City,
        ev.Location.VenueName,
        ev.Location.Address,
        ev.StartDateTime,
        ev.EndDateTime,
        b.BookingDetail.SeatCount,
        b.BookingDetail.UnitPrice,
        b.BookingDetail.TotalAmount,
        b.Status,
        b.DisplayStatus(ev, now),
        b.BookedAt,
        b.CancelledAt,
        b.CancellationReason,
        b.CanCancel(ev, now));

    public static AttendeeDto ToAttendeeDto(this Booking b, Event ev, DateTime now) => new(
        b.BookingId,
        b.BookingReference,
        b.User.FullName,
        b.User.Email,
        b.User.PhoneNumber,
        b.BookingDetail.SeatCount,
        b.BookingDetail.TotalAmount,
        b.Status,
        b.BookedAt,
        b.CanCancel(ev, now));
}
