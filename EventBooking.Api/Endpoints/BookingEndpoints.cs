
using EventBooking.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Endpoints;

public static class BookingEndpoints
{
    public static void MapBookingEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/bookings")
            .WithTags("Bookings");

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

            return Results.Ok(booking);
        });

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
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    b.Id,
                    b.TicketTypeId,
                    b.UserId,
                    b.Quantity,
                    b.UnitPrice,
                    b.TotalPrice,
                    b.Status,
                    b.RejectionReason,
                    b.CreatedAt,
                    b.ProcessedAt
                })
                .ToListAsync();

            return Results.Ok(bookings);
        });
    }
}
