using EventBooking.Data.Context;
using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EventBooking.Tests.Data;

/// Checks the EF model against docs/DATABASE.md. No database connection is opened.
public class AppDbContextModelTests
{
    private static AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=(unused);Database=ModelOnly;Trusted_Connection=True")
            .Options);

    [Fact]
    public void Migrations_are_up_to_date_with_the_model()
    {
        using var context = CreateContext();
        Assert.False(context.Database.HasPendingModelChanges(),
            "Model changed without a migration. Run: dotnet ef migrations add <Name> -p EventBooking.Data -s EventBooking.API");
    }

    [Theory]
    [InlineData(typeof(Role), 3)]
    [InlineData(typeof(Category), 6)]
    [InlineData(typeof(EventBooking.Models.Entities.Location), 7)]
    public void Lookup_tables_are_seeded(Type entity, int expectedRows)
    {
        using var context = CreateContext();
        // Seed data is only kept on the design-time model.
        var model = context.GetService<IDesignTimeModel>().Model;
        Assert.Equal(expectedRows, model.FindEntityType(entity)!.GetSeedData().Count());
    }

    [Fact]
    public void Only_the_documented_relationships_cascade()
    {
        using var context = CreateContext();

        var cascading = context.Model.GetEntityTypes()
            .SelectMany(t => t.GetForeignKeys())
            .Where(fk => fk.DeleteBehavior == DeleteBehavior.Cascade)
            .Select(fk => $"{fk.DeclaringEntityType.ClrType.Name}.{fk.Properties[0].Name}")
            .Order()
            .ToArray();

        Assert.Equal(["BookingDetail.BookingId", "Notification.UserId", "RefreshToken.UserId"], cascading);
    }

    [Fact]
    public void Only_one_active_booking_per_user_and_event()
    {
        using var context = CreateContext();
        var index = context.Model.FindEntityType(typeof(Booking))!.GetIndexes()
            .Single(i => i.GetDatabaseName() == "UX_Bookings_User_Event_Active");

        Assert.True(index.IsUnique);
        Assert.Equal("[Status] = 1", index.GetFilter());
    }
}
