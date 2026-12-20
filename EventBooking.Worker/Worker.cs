using EventBooking.Api.Data;
using EventBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Worker;

public class Worker(
    IServiceScopeFactory scopeFactory,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<EventBookingDbContext>();

            var pendingCount = await db.Bookings
                .CountAsync(
                    b => b.Status == BookingStatuses.Pending,
                    stoppingToken);

            logger.LogInformation(
                "SQL Server connection verified. Pending bookings: {Count}",
                pendingCount);
        }

        logger.LogInformation(
            "Booking Worker ready for RabbitMQ integration.");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
