using EventBooking.Data.Seed;
using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

public class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("Locations");
        builder.HasKey(l => l.LocationId);

        builder.Property(l => l.City).HasMaxLength(100).IsRequired();
        builder.Property(l => l.VenueName).HasMaxLength(150).IsRequired();
        builder.Property(l => l.Address).HasMaxLength(300).IsRequired();
        builder.Property(l => l.State).HasMaxLength(100);
        builder.Property(l => l.IsActive).HasDefaultValue(true).HasSentinel(true);

        builder.ConfigureAudit();

        builder.HasIndex(l => new { l.City, l.VenueName }).IsUnique().HasDatabaseName("UX_Locations_City_Venue");
        builder.HasIndex(l => l.City).HasDatabaseName("IX_Locations_City");

        builder.HasData(SeedData.Locations);
    }
}
