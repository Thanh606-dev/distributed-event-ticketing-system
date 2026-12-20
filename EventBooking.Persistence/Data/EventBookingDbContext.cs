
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

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("OutboxMessages");

            entity.HasKey(o => o.Id);

            entity.HasIndex(o => o.BookingId)
                .IsUnique();

            entity.HasIndex(o => o.PublishedAt);

            entity.HasOne(o => o.Booking)
                .WithMany()
                .HasForeignKey(o => o.BookingId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Events
        modelBuilder.Entity<Event>(entity =>
        {
            entity.ToTable("Events");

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

        // TicketTypes
        modelBuilder.Entity<TicketType>(entity =>
        {
            entity.ToTable("TicketTypes", table =>
            {
                table.HasCheckConstraint(
                    "CK_TicketTypes_Price",
                    "[Price] >= 0");

                table.HasCheckConstraint(
                    "CK_TicketTypes_TotalQuantity",
                    "[TotalQuantity] > 0");

                table.HasCheckConstraint(
                    "CK_TicketTypes_SoldQuantity",
                    "[SoldQuantity] >= 0 AND [SoldQuantity] <= [TotalQuantity]");
            });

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

        // Bookings
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.ToTable("Bookings");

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

