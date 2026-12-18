using EventBooking.Mobile.Models;

namespace EventBooking.Tests.Mobile;

internal static class TestData
{
    public static EventDetails Event(int availableSeats = 50, decimal fee = 250m, int capacity = 100) => new(
        EventId: 7,
        Title: "Tech Summit",
        Description: "A day of talks",
        BannerImageUrl: null,
        Category: new EventCategory(1, "Technology", null, "technology"),
        Location: new EventLocation(1, "Hyderabad", "HITEX Exhibition Centre", "Kondapur", "Telangana"),
        OrganizerId: 2,
        OrganizerName: "Org",
        StartDateTime: DateTime.UtcNow.AddDays(10),
        EndDateTime: DateTime.UtcNow.AddDays(10).AddHours(3),
        Capacity: capacity,
        BookedSeats: capacity - availableSeats,
        AvailableSeats: availableSeats,
        Fee: fee,
        Status: EventStatus.Published,
        IsFeatured: false,
        IsCompleted: false,
        IsBookable: availableSeats > 0,
        CancellationReason: null,
        RowVersion: "AAAAAAAAB9E=");

    public static BookingDetails Booking(int seats = 2, decimal unitPrice = 250m) => new(
        BookingId: 11,
        BookingReference: "EB-261207-ABC123",
        EventId: 7,
        EventTitle: "Tech Summit",
        BannerImageUrl: null,
        City: "Hyderabad",
        VenueName: "HITEX Exhibition Centre",
        Address: "Kondapur",
        StartDateTime: DateTime.UtcNow.AddDays(10),
        EndDateTime: DateTime.UtcNow.AddDays(10).AddHours(3),
        SeatCount: seats,
        UnitPrice: unitPrice,
        TotalAmount: seats * unitPrice,
        Status: BookingStatus.Confirmed,
        DisplayStatus: BookingDisplayStatus.Upcoming,
        BookedAt: DateTime.UtcNow,
        CancelledAt: null,
        CancellationReason: null,
        CanCancel: true);

    public static BookingSummary Summary(int id, BookingDisplayStatus status, int daysFromNow) => new(
        id, $"EB-REF-{id}", 7, "Tech Summit", null, "Hyderabad", "HITEX", DateTime.UtcNow.AddDays(daysFromNow),
        1, 250m, status == BookingDisplayStatus.Cancelled ? BookingStatus.Cancelled : BookingStatus.Confirmed, status);

    public static EventSummary EventSummary(int id, DateTime startUtc) => new(
        id, $"Event {id}", null, "Music", "Hyderabad", "HITEX", startUtc, startUtc.AddHours(3),
        250m, 100, 60, EventStatus.Published, IsFeatured: false, IsCompleted: false);
}
