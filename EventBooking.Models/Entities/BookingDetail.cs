namespace EventBooking.Models.Entities;

/// Seat count and price for a booking 
public class BookingDetail
{
    public int BookingDetailId { get; set; }

    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public int SeatCount { get; set; }

    /// Copy of Event.Fee at booking time.
    public decimal UnitPrice { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; }
}
