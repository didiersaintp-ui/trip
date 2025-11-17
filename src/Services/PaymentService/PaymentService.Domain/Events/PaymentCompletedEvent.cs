using BuildingBlocks.Common.Entities;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Events;

/// <summary>
/// Domain event raised when a payment is successfully completed
/// </summary>
public sealed record PaymentCompletedEvent : DomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public Money Amount { get; init; }
    public PaymentMethod PaymentMethod { get; init; }
    public string StripeChargeId { get; init; }

    public PaymentCompletedEvent(
        Guid paymentId,
        Guid bookingId,
        Guid userId,
        Money amount,
        PaymentMethod paymentMethod,
        string stripeChargeId)
    {
        PaymentId = paymentId;
        BookingId = bookingId;
        UserId = userId;
        Amount = amount;
        PaymentMethod = paymentMethod;
        StripeChargeId = stripeChargeId;
    }
}
