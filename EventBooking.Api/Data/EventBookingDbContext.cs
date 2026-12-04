
using EventBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Data;

public class EventBookingDbContext : DbContext
{
    public EventBookingDbContext(
        DbContextOptions<EventBookingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();

    public DbSet<TicketType> TicketTypes =>
        Set<TicketType>();

    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.Description)
                .HasMaxLength(2000);

            entity.Property(e => e.Location)
                .IsRequired()
                .HasMaxLength(500);
        });

        modelBuilder.Entity<TicketType>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(t => t.Price)
                .HasPrecision(18, 2);

            entity.Ignore(t => t.RemainingQuantity);

            entity.HasOne(t => t.Event)
                .WithMany()
                .HasForeignKey(t => t.EventId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(b => b.Id);

            entity.Property(b => b.UserId)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(b => b.UnitPrice)
                .HasPrecision(18, 2);

            entity.Property(b => b.TotalPrice)
                .HasPrecision(18, 2);

            entity.Property(b => b.Status)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue(BookingStatuses.Pending);

            entity.Property(b => b.RejectionReason)
                .HasMaxLength(500);

            entity.HasIndex(b => b.UserId);

            entity.HasIndex(b => b.Status);

            entity.HasOne(b => b.TicketType)
                .WithMany()
                .HasForeignKey(b => b.TicketTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
