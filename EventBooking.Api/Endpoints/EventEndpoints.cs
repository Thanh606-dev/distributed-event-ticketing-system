
using EventBooking.Api.Data;
using EventBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Endpoints;

public static class EventEndpoints
{
    public static void MapEventEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/events")
            .WithTags("Events");

        group.MapGet("/", async (
            EventBookingDbContext db) =>
        {
            var events = await db.Events
                .AsNoTracking()
                .OrderBy(e => e.StartTime)
                .ToListAsync();

            return Results.Ok(events);
        });

        group.MapGet("/{id:int}", async (
            int id,
            EventBookingDbContext db) =>
        {
            var eventItem = await db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            return eventItem is null
                ? Results.NotFound()
                : Results.Ok(eventItem);
        });

        group.MapPost("/", async (
            CreateEventRequest request,
            EventBookingDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name)
                || request.Name.Length > 200
                || string.IsNullOrWhiteSpace(request.Location)
                || request.Location.Length > 500
                || (request.Description?.Length ?? 0) > 2000)
            {
                return Results.BadRequest(new
                {
                    message = "Invalid event information."
                });
            }

            if (request.StartTime == default
                || request.EndTime <= request.StartTime)
            {
                return Results.BadRequest(new
                {
                    message = "Invalid event time."
                });
            }

            var eventItem = new Event
            {
                Name = request.Name.Trim(),
                Description = request.Description ?? "",
                Location = request.Location.Trim(),
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.Events.Add(eventItem);

            await db.SaveChangesAsync();

            return Results.Created(
                $"/api/events/{eventItem.Id}",
                eventItem);
        });
    }
}

public record CreateEventRequest(
    string Name,
    string? Description,
    string Location,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime);
