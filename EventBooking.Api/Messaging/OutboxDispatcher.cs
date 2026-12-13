using EventBooking.Api.Data;
using EventBooking.Contracts;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Api.Messaging;

public sealed class OutboxDispatcher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxDispatcher> _logger;

    public OutboxDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<OutboxDispatcher> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox Dispatcher started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Outbox dispatch failed. Retrying in 3 seconds.");
            }

            await Task.Delay(
                TimeSpan.FromSeconds(3),
                stoppingToken);
        }
    }

    private async Task DispatchAsync(
        CancellationToken cancellationToken)
    {
        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<EventBookingDbContext>();

        var publisher = scope.ServiceProvider
            .GetRequiredService<IBookingPublisher>();

        var messages = await db.OutboxMessages
            .AsNoTracking()
            .Where(m => m.PublishedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var item in messages)
        {
            var message = new BookingRequestedMessage(
                item.Id,
                item.BookingId,
                item.CreatedAt);

            await publisher.PublishAsync(
                message,
                cancellationToken);

            var publishedAt = DateTimeOffset.UtcNow;

            await db.OutboxMessages
                .Where(m => m.Id == item.Id
                    && m.PublishedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        m => m.PublishedAt,
                        (DateTimeOffset?)publishedAt),
                    cancellationToken);

            _logger.LogInformation(
                "Outbox message {MessageId} published for booking {BookingId}",
                item.Id,
                item.BookingId);
        }
    }
}
