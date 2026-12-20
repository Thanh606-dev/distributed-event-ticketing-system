using EventBooking.Api.Data;
using EventBooking.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Worker.Services;

public enum BookingProcessingResult
{
    Confirmed,
    Rejected,
    AlreadyProcessed,
    NotFound
}

public class BookingProcessor(EventBookingDbContext db)
{
    public async Task<BookingProcessingResult> ProcessAsync(
        int bookingId,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var booking = await db.Bookings
            .AsNoTracking()
            .SingleOrDefaultAsync(
                b => b.Id == bookingId,
                cancellationToken);

        if (booking is null)
        {
            return BookingProcessingResult.NotFound;
        }

        if (booking.Status != BookingStatuses.Pending)
        {
            return BookingProcessingResult.AlreadyProcessed;
        }

        var updatedStock = 0;

        if (booking.Quantity > 0)
        {
            updatedStock = await db.TicketTypes
                .Where(t => t.Id == booking.TicketTypeId
                    && t.TotalQuantity - t.SoldQuantity
                        >= booking.Quantity)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        t => t.SoldQuantity,
                        t => t.SoldQuantity + booking.Quantity),
                    cancellationToken);
        }

        var nextStatus = updatedStock == 1
            ? BookingStatuses.Confirmed
            : BookingStatuses.Rejected;

        string? rejectionReason = updatedStock == 1
            ? null
            : booking.Quantity <= 0
                ? "Invalid booking quantity."
                : "Insufficient remaining tickets.";

        DateTimeOffset? processedAt = DateTimeOffset.UtcNow;

        var updatedBooking = await db.Bookings
            .Where(b => b.Id == bookingId
                && b.Status == BookingStatuses.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(b => b.Status, nextStatus)
                    .SetProperty(b => b.RejectionReason, rejectionReason)
                    .SetProperty(b => b.ProcessedAt, processedAt),
                cancellationToken);

        if (updatedBooking != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return BookingProcessingResult.AlreadyProcessed;
        }

        await transaction.CommitAsync(cancellationToken);

        return updatedStock == 1
            ? BookingProcessingResult.Confirmed
            : BookingProcessingResult.Rejected;
    }
}
