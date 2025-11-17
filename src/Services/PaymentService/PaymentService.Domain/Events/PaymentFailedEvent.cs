using BuildingBlocks.Common.Entities;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Events;

/// <summary>
/// Domain event raised when a payment fails
/// </summary>
public sealed record PaymentFailedEvent : DomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public Money Amount { get; init; }
    public string FailureReason { get; init; }

    public PaymentFailedEvent(
        Guid paymentId,
        Guid bookingId,
        Guid userId,
        Money amount,
        string failureReason)
    {
        PaymentId = paymentId;
        BookingId = bookingId;
        UserId = userId;
        Amount = amount;
        FailureReason = failureReason;
    }
}
