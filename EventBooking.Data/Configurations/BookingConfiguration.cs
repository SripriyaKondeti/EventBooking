using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", t =>
        {
            t.HasCheckConstraint("CK_Bookings_Status", "[Status] IN (1, 2)");
            t.HasCheckConstraint("CK_Bookings_Cancel",
                "([Status] = 1 AND [CancelledAt] IS NULL) OR ([Status] = 2 AND [CancelledAt] IS NOT NULL)");
        });

        builder.HasKey(b => b.BookingId);

        builder.Property(b => b.BookingReference).HasMaxLength(20).IsRequired();
        builder.Property(b => b.Status)
            .HasDefaultValue(BookingStatus.Confirmed)
            .HasSentinel(BookingStatus.Confirmed);
        builder.Property(b => b.BookedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(b => b.CancellationReason).HasMaxLength(500);
        builder.Property(b => b.RowVersion).IsRowVersion();

        builder.ConfigureAudit();

        builder.HasIndex(b => b.BookingReference).IsUnique().HasDatabaseName("UX_Bookings_Reference");

        // Only one active (Confirmed) booking per user per event. Rebooking after a cancel is allowed.
        builder.HasIndex(b => new { b.UserId, b.EventId })
            .IsUnique()
            .HasFilter("[Status] = 1")
            .HasDatabaseName("UX_Bookings_User_Event_Active");

        builder.HasIndex(b => new { b.UserId, b.Status }).HasDatabaseName("IX_Bookings_User_Status");
        builder.HasIndex(b => new { b.EventId, b.Status }).HasDatabaseName("IX_Bookings_Event_Status");

        builder.HasOne(b => b.User)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.CancelledByUser)
            .WithMany()
            .HasForeignKey(b => b.CancelledByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.Event)
            .WithMany(e => e.Bookings)
            .HasForeignKey(b => b.EventId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(b => b.BookingDetail)
            .WithOne(d => d.Booking)
            .HasForeignKey<BookingDetail>(d => d.BookingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
