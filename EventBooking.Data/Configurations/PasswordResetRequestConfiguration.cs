using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

public class PasswordResetRequestConfiguration : IEntityTypeConfiguration<PasswordResetRequest>
{
    /// One open request per user; a second "forgot password" while one is pending is ignored.
    public const string PendingPerUserIndex = "UX_PasswordResetRequests_User_Pending";

    public void Configure(EntityTypeBuilder<PasswordResetRequest> builder)
    {
        builder.ToTable("PasswordResetRequests", t =>
        {
            t.HasCheckConstraint("CK_PasswordResetRequests_Status", "[Status] IN (1, 2, 3)");
            // Pending: not resolved yet. Completed or rejected: when and by whom.
            t.HasCheckConstraint("CK_PasswordResetRequests_Resolved",
                "([Status] = 1 AND [ResolvedAt] IS NULL AND [ResolvedByUserId] IS NULL) OR " +
                "([Status] IN (2, 3) AND [ResolvedAt] IS NOT NULL AND [ResolvedByUserId] IS NOT NULL)");
        });

        builder.HasKey(r => r.PasswordResetRequestId);

        builder.Property(r => r.RequestedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(r => r.RowVersion).IsRowVersion();

        builder.HasIndex(r => r.UserId)
            .IsUnique()
            .HasFilter("[Status] = 1")
            .HasDatabaseName(PendingPerUserIndex);

        // Admin list: pending first, newest first.
        builder.HasIndex(r => new { r.Status, r.RequestedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_PasswordResetRequests_Status_Requested");

        // Users are never hard-deleted (they are deactivated), so nothing cascades.
        builder.HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(r => r.ResolvedBy)
            .WithMany()
            .HasForeignKey(r => r.ResolvedByUserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
