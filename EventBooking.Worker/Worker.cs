using System.Text.Json;
using EventBooking.Contracts;
using EventBooking.Worker.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EventBooking.Worker;

public class Worker(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    ILogger<Worker> logger) : BackgroundService
{
    private const string QueueName = "booking.requests";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:HostName"]
                ?? "localhost",

            Port = configuration.GetValue<int>(
                "RabbitMQ:Port", 5672),

            UserName = configuration["RabbitMQ:UserName"]
                ?? throw new InvalidOperationException(
                    "RabbitMQ username is missing."),

            Password = configuration["RabbitMQ:Password"]
                ?? throw new InvalidOperationException(
                    "RabbitMQ password is missing."),

            AutomaticRecoveryEnabled = false
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(factory, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex,
                    "RabbitMQ connection interrupted.");
            }

            if (!stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation(
                    "Reconnecting to RabbitMQ in 5 seconds.");

                await Task.Delay(
                    TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(
        ConnectionFactory factory,
        CancellationToken cancellationToken)
    {
        await using var connection =
            await factory.CreateConnectionAsync(cancellationToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        var disconnected = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        channel.ChannelShutdownAsync += (_, _) =>
        {
            disconnected.TrySetResult(true);
            return Task.CompletedTask;
        };

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.UnregisteredAsync += (_, _) =>
        {
            disconnected.TrySetResult(true);
            return Task.CompletedTask;
        };

        consumer.ReceivedAsync += async (_, delivery) =>
        {
            await HandleDeliveryAsync(
                channel, delivery, cancellationToken);
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Listening on RabbitMQ queue {QueueName}", QueueName);

        await disconnected.Task.WaitAsync(cancellationToken);
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        BookingRequestedMessage? message;

        try
        {
            message = JsonSerializer
                .Deserialize<BookingRequestedMessage>(
                    delivery.Body.Span);
        }
        catch (JsonException)
        {
            message = null;
        }

        if (message is null
            || message.BookingId <= 0
            || message.MessageId == Guid.Empty)
        {
            logger.LogWarning("Invalid booking message.");

            await channel.BasicNackAsync(
                delivery.DeliveryTag,
                multiple: false,
                requeue: false,
                cancellationToken: cancellationToken);

            return;
        }

        logger.LogInformation(
            "Received booking {BookingId}, message {MessageId}",
            message.BookingId, message.MessageId);

        BookingProcessingResult result;

        try
        {
            await using var scope =
                scopeFactory.CreateAsyncScope();

            var processor = scope.ServiceProvider
                .GetRequiredService<BookingProcessor>();

            result = await processor.ProcessAsync(
                message.BookingId, cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Booking {BookingId} processing failed.",
                message.BookingId);

            await Task.Delay(
                TimeSpan.FromSeconds(5), cancellationToken);

            await channel.BasicNackAsync(
                delivery.DeliveryTag,
                multiple: false,
                requeue: true,
                cancellationToken: cancellationToken);

            return;
        }

        if (result == BookingProcessingResult.NotFound)
        {
            logger.LogWarning(
                "Booking {BookingId} not found.",
                message.BookingId);

            await channel.BasicNackAsync(
                delivery.DeliveryTag,
                multiple: false,
                requeue: false,
                cancellationToken: cancellationToken);

            return;
        }

        await channel.BasicAckAsync(
            delivery.DeliveryTag,
            multiple: false,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Booking {BookingId} processed: {Result}. ACK sent.",
            message.BookingId, result);
    }
}
