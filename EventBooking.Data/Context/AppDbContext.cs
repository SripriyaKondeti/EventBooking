using EventBooking.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Data.Context;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingDetail> BookingDetails => Set<BookingDetail>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Relationships that EF Core cannot infer on its own.

        // Event.Organizer -> User.OrganizedEvents
        modelBuilder.Entity<Event>()
            .HasOne(e => e.Organizer)
            .WithMany(u => u.OrganizedEvents)
            .HasForeignKey(e => e.OrganizerId);

        // Booking has two links to User: the owner and who cancelled it.
        modelBuilder.Entity<Booking>()
            .HasOne(b => b.User)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.UserId);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.CancelledByUser)
            .WithMany()
            .HasForeignKey(b => b.CancelledByUserId);

        // Booking 1 : 1 BookingDetail
        modelBuilder.Entity<Booking>()
            .HasOne(b => b.BookingDetail)
            .WithOne(d => d.Booking)
            .HasForeignKey<BookingDetail>(d => d.BookingId);

        // Concurrency tokens
        modelBuilder.Entity<Event>().Property(e => e.RowVersion).IsRowVersion();
        modelBuilder.Entity<Booking>().Property(b => b.RowVersion).IsRowVersion();

        // Money columns
        modelBuilder.Entity<Event>().Property(e => e.Fee).HasPrecision(10, 2);
        modelBuilder.Entity<BookingDetail>().Property(d => d.UnitPrice).HasPrecision(10, 2);
        modelBuilder.Entity<BookingDetail>().Property(d => d.TotalAmount).HasPrecision(12, 2);
    }
}
