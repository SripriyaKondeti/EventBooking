using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

/// Audit block shared by Users, Categories, Locations, Events and Bookings.
internal static class AuditableEntityConfiguration
{
    public static void ConfigureAudit<T>(this EntityTypeBuilder<T> builder) where T : AuditableEntity
    {
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
    }
}
