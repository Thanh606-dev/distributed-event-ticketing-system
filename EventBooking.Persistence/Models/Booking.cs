
namespace EventBooking.Api.Models;

public class Booking
{
    public int Id { get; set; }

    public int TicketTypeId { get; set; }

    public TicketType TicketType { get; set; } = null!;

    public string UserId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TotalPrice { get; set; }

    public string Status { get; set; } = BookingStatuses.Pending;

    public string? RejectionReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset? ProcessedAt { get; set; }
}
