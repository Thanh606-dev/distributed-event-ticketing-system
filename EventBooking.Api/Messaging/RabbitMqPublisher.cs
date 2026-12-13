using System.Text.Json;
using EventBooking.Contracts;
using RabbitMQ.Client;

namespace EventBooking.Api.Messaging;

public sealed class RabbitMqPublisher : IBookingPublisher
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public const string QueueName = "booking.requests";

    public RabbitMqPublisher(
        IConfiguration configuration,
        ILogger<RabbitMqPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task PublishAsync(
        BookingRequestedMessage message,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"]
                ?? "localhost",

            Port = _configuration.GetValue<int>(
                "RabbitMQ:Port", 5672),

            UserName = _configuration["RabbitMQ:UserName"]
                ?? throw new InvalidOperationException(
                    "RabbitMQ username is missing."),

            Password = _configuration["RabbitMQ:Password"]
                ?? throw new InvalidOperationException(
                    "RabbitMQ password is missing.")
        };

        await using var connection =
            await factory.CreateConnectionAsync(
                cancellationToken);

        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        await using var channel =
            await connection.CreateChannelAsync(
                channelOptions, cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = message.MessageId.ToString()
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueName,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Published booking message {MessageId} for booking {BookingId}",
            message.MessageId,
            message.BookingId);
    }
}
