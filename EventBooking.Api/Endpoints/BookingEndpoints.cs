using EventBooking.Api.Data;
using EventBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Endpoints;

public static class BookingEndpoints
{
    public static void MapBookingEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/bookings")
            .WithTags("Bookings");

        // Create booking
        group.MapPost("/", async (
            CreateBookingRequest request,
            EventBookingDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.UserId)
                || request.UserId.Length > 100
                || request.TicketTypeId <= 0
                || request.Quantity <= 0)
            {
                return Results.BadRequest(new
                {
                    message = "Invalid booking information."
                });
            }

            var ticket = await db.TicketTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    t => t.Id == request.TicketTypeId);

            if (ticket is null)
            {
                return Results.NotFound(new
                {
                    message = "Ticket type not found."
                });
            }

            var totalPrice = ticket.Price * request.Quantity;

            if (totalPrice > 9999999999999999.99m)
            {
                return Results.BadRequest(new
                {
                    message = "Total price exceeds allowed limit."
                });
            }

            var booking = new Booking
            {
                TicketTypeId = ticket.Id,
                UserId = request.UserId.Trim(),
                Quantity = request.Quantity,
                UnitPrice = ticket.Price,
                TotalPrice = totalPrice,
                Status = BookingStatuses.Pending,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var outboxMessage = new OutboxMessage
            {
                Id = Guid.NewGuid(),
                Booking = booking,
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.Bookings.Add(booking);
            db.OutboxMessages.Add(outboxMessage);

            await db.SaveChangesAsync();

            return Results.Accepted(
                $"/api/bookings/{booking.Id}",
                ToResponse(booking));
        });

        // Get booking by ID
        group.MapGet("/{id:int}", async (
            int id,
            EventBookingDbContext db) =>
        {
            var booking = await db.Bookings
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking is null)
            {
                return Results.NotFound(new
                {
                    message = "Booking not found."
                });
            }

            return Results.Ok(ToResponse(booking));
        });

        // Get bookings by user ID
        group.MapGet("/", async (
            string? userId,
            EventBookingDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(userId)
                || userId.Length > 100)
            {
                return Results.BadRequest(new
                {
                    message = "A valid user ID is required."
                });
            }

            var bookings = await db.Bookings
                .AsNoTracking()
                .Where(b => b.UserId == userId.Trim())
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return Results.Ok(bookings.Select(ToResponse));
        });
    }

    private static object ToResponse(Booking booking)
    {
        return new
        {
            booking.Id,
            booking.TicketTypeId,
            booking.UserId,
            booking.Quantity,
            booking.UnitPrice,
            booking.TotalPrice,
            booking.Status,
            booking.RejectionReason,
            booking.CreatedAt,
            booking.ProcessedAt
        };
    }
}

public record CreateBookingRequest(
    string UserId,
    int TicketTypeId,
    int Quantity);
