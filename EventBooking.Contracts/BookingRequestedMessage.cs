
namespace EventBooking.Contracts;

public sealed record BookingRequestedMessage(
    Guid MessageId,
    int BookingId,
    DateTimeOffset RequestedAt);
