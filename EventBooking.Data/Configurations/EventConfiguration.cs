using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("Events", t =>
        {
            t.HasCheckConstraint("CK_Events_Dates", "[EndDateTime] > [StartDateTime]");
            t.HasCheckConstraint("CK_Events_Capacity", "[Capacity] > 0");
            // Last line of defence against overbooking.
            t.HasCheckConstraint("CK_Events_BookedSeats", "[BookedSeats] >= 0 AND [BookedSeats] <= [Capacity]");
            t.HasCheckConstraint("CK_Events_Fee", "[Fee] >= 0");
            t.HasCheckConstraint("CK_Events_Status", "[Status] IN (0, 1, 2)");
        });

        builder.HasKey(e => e.EventId);

        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(4000).IsRequired();
        builder.Property(e => e.BannerImageUrl).HasMaxLength(500);
        builder.Property(e => e.BookedSeats).HasDefaultValue(0);
        builder.Property(e => e.Fee).HasPrecision(10, 2).HasDefaultValue(0m);
        builder.Property(e => e.Status).HasDefaultValue(EventStatus.Draft);
        builder.Property(e => e.IsFeatured).HasDefaultValue(false);
        builder.Property(e => e.CancellationReason).HasMaxLength(500);
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.ConfigureAudit();

        builder.HasIndex(e => new { e.Status, e.StartDateTime }).HasDatabaseName("IX_Events_Status_Start");
        builder.HasIndex(e => new { e.CategoryId, e.StartDateTime }).HasDatabaseName("IX_Events_Category_Start");
        builder.HasIndex(e => new { e.LocationId, e.StartDateTime }).HasDatabaseName("IX_Events_Location_Start");
        builder.HasIndex(e => e.OrganizerId).HasDatabaseName("IX_Events_Organizer");
        builder.HasIndex(e => e.StartDateTime).HasFilter("[IsFeatured] = 1").HasDatabaseName("IX_Events_Featured");
        builder.HasIndex(e => e.Title).HasDatabaseName("IX_Events_Title");

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(e => e.Location)
            .WithMany(l => l.Events)
            .HasForeignKey(e => e.LocationId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(e => e.Organizer)
            .WithMany(u => u.OrganizedEvents)
            .HasForeignKey(e => e.OrganizerId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
