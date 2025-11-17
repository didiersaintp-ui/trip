namespace BookingService.Domain.Events;

/// <summary>
/// Domain event raised when a booking is cancelled
/// </summary>
public class BookingCancelledEvent
{
    public Guid BookingId { get; }
    public Guid UserId { get; }
    public string BookingReference { get; }
    public DateTime CancelledAt { get; }
    public string Reason { get; }
    public decimal? RefundAmount { get; }
    public Guid? PaymentId { get; }

    public BookingCancelledEvent(
        Guid bookingId,
        Guid userId,
        string bookingReference,
        DateTime cancelledAt,
        string reason,
        decimal? refundAmount,
        Guid? paymentId)
    {
        BookingId = bookingId;
        UserId = userId;
        BookingReference = bookingReference;
        CancelledAt = cancelledAt;
        Reason = reason;
        RefundAmount = refundAmount;
        PaymentId = paymentId;
    }
}
