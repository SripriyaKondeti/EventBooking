using EventBooking.Models.Entities;
using EventBooking.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", t =>
            t.HasCheckConstraint("CK_Users_Email", "[Email] LIKE '%_@_%._%'"));

        builder.HasKey(u => u.UserId);

        builder.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(u => u.PhoneNumber).HasMaxLength(20);

        // The C# initialisers already hold these defaults. The sentinel tells EF to send the
        // column only when the value differs from it (for example IsActive = false).
        builder.Property(u => u.RoleId).HasDefaultValue((int)UserRole.User).HasSentinel((int)UserRole.User);
        builder.Property(u => u.IsActive).HasDefaultValue(true).HasSentinel(true);

        builder.ConfigureAudit();

        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UX_Users_Email");

        builder.HasOne(u => u.Role)
            .WithMany(r => r.Users)
            .HasForeignKey(u => u.RoleId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
