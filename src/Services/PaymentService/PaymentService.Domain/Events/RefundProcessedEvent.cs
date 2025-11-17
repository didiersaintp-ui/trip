using BuildingBlocks.Common.Entities;
using PaymentService.Domain.ValueObjects;
using PaymentService.Domain.Entities;

namespace PaymentService.Domain.Events;

/// <summary>
/// Domain event raised when a refund is processed
/// </summary>
public sealed record RefundProcessedEvent : DomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid RefundId { get; init; }
    public Guid BookingId { get; init; }
    public Money RefundAmount { get; init; }
    public RefundReason Reason { get; init; }

    public RefundProcessedEvent(
        Guid paymentId,
        Guid refundId,
        Guid bookingId,
        Money refundAmount,
        RefundReason reason)
    {
        PaymentId = paymentId;
        RefundId = refundId;
        BookingId = bookingId;
        RefundAmount = refundAmount;
        Reason = reason;
    }
}
