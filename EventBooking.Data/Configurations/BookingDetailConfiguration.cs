using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

public class BookingDetailConfiguration : IEntityTypeConfiguration<BookingDetail>
{
    public void Configure(EntityTypeBuilder<BookingDetail> builder)
    {
        builder.ToTable("BookingDetails", t =>
        {
            t.HasCheckConstraint("CK_BookingDetails_Seats", "[SeatCount] BETWEEN 1 AND 10");
            t.HasCheckConstraint("CK_BookingDetails_Price", "[UnitPrice] >= 0");
        });

        builder.HasKey(d => d.BookingDetailId);

        builder.Property(d => d.UnitPrice).HasPrecision(10, 2);

        // Computed and stored by SQL Server. EF never writes it, and reads it back after a save.
        builder.Property(d => d.TotalAmount)
            .HasPrecision(12, 2)
            .HasComputedColumnSql("[SeatCount] * [UnitPrice]", stored: true);

        builder.Property(d => d.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

        // Unique, so each booking has exactly one detail row (1 : 1).
        builder.HasIndex(d => d.BookingId).IsUnique().HasDatabaseName("UX_BookingDetails_Booking");
    }
}
