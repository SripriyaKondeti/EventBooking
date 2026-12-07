using EventBooking.Data.Seed;
using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventBooking.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(c => c.CategoryId);

        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(300);
        builder.Property(c => c.IconName).HasMaxLength(50);
        builder.Property(c => c.IsActive).HasDefaultValue(true).HasSentinel(true);

        builder.ConfigureAudit();

        builder.HasIndex(c => c.Name).IsUnique().HasDatabaseName("UX_Categories_Name");

        builder.HasData(SeedData.Categories);
    }
}
