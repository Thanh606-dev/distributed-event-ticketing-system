namespace EventBooking.Api.Models;

public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int BookingId { get; set; }

    public Booking Booking { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset? PublishedAt { get; set; }
}
