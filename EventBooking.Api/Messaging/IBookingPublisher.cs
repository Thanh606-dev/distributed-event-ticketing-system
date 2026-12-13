using EventBooking.Contracts;

namespace EventBooking.Api.Messaging;

public interface IBookingPublisher
{
    Task PublishAsync(
        BookingRequestedMessage message,
        CancellationToken cancellationToken = default);
}
