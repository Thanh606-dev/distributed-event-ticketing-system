
using EventBooking.Api.Data;
using EventBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Endpoints;

public static class TicketTypeEndpoints
{
    public static void MapTicketTypeEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/ticket-types")
            .WithTags("TicketTypes");

        group.MapPost("/", async (
            CreateTicketTypeRequest request,
            EventBookingDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name)
                || request.Name.Length > 100
                || request.Price < 0
                || request.Price > 9999999999999999.99m
                || decimal.Round(request.Price, 2) != request.Price
                || request.TotalQuantity <= 0)
            {
                return Results.BadRequest(new
                {
                    message = "Invalid ticket information."
                });
            }

            var eventExists = await db.Events
                .AnyAsync(e => e.Id == request.EventId);

            if (!eventExists)
            {
                return Results.NotFound(new
                {
                    message = "Event not found."
                });
            }

            var ticket = new TicketType
            {
                EventId = request.EventId,
                Name = request.Name.Trim(),
                Price = request.Price,
                TotalQuantity = request.TotalQuantity,
                SoldQuantity = 0
            };

            db.TicketTypes.Add(ticket);

            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is
                    Microsoft.Data.SqlClient.SqlException
                    { Number: 547 })
            {
                return Results.Conflict(new
                {
                    message = "Event is no longer available."
                });
            }

            return Results.Created(
                $"/api/ticket-types/{ticket.Id}",
                ToResponse(ticket));
        });

        group.MapGet("/{id:int}", async (
            int id,
            EventBookingDbContext db) =>
        {
            var ticket = await db.TicketTypes
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id);

            return ticket is null
                ? Results.NotFound()
                : Results.Ok(ToResponse(ticket));
        });

        app.MapGet("/api/events/{eventId:int}/ticket-types",
            async (int eventId, EventBookingDbContext db) =>
        {
            if (!await db.Events.AnyAsync(e => e.Id == eventId))
            {
                return Results.NotFound();
            }

            var tickets = await db.TicketTypes
                .AsNoTracking()
                .Where(t => t.EventId == eventId)
                .OrderBy(t => t.Price)
                .ToListAsync();

            return Results.Ok(tickets.Select(ToResponse));
        })
        .WithTags("TicketTypes");
    }

    private static TicketTypeResponse ToResponse(TicketType ticket)
    {
        return new TicketTypeResponse(
            ticket.Id,
            ticket.EventId,
            ticket.Name,
            ticket.Price,
            ticket.TotalQuantity,
            ticket.SoldQuantity,
            ticket.RemainingQuantity);
    }
}

public record CreateTicketTypeRequest(
    int EventId,
    string Name,
    decimal Price,
    int TotalQuantity);

public record TicketTypeResponse(
    int Id,
    int EventId,
    string Name,
    decimal Price,
    int TotalQuantity,
    int SoldQuantity,
    int RemainingQuantity);
