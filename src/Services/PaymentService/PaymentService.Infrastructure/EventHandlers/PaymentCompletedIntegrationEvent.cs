using BuildingBlocks.EventBus.Abstractions;

namespace PaymentService.Infrastructure.EventHandlers;

/// <summary>
/// Integration event published when a payment is completed
/// Other services (Booking, Notification) subscribe to this event
/// </summary>
public record PaymentCompletedIntegrationEvent : IntegrationEvent
{
    public Guid PaymentId { get; init; }
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; }
    public string PaymentMethod { get; init; }
    public string StripeChargeId { get; init; }
    public DateTime CompletedAt { get; init; }

    public PaymentCompletedIntegrationEvent(
        Guid paymentId,
        Guid bookingId,
        Guid userId,
        decimal amount,
        string currency,
        string paymentMethod,
        string stripeChargeId)
    {
        PaymentId = paymentId;
        BookingId = bookingId;
        UserId = userId;
        Amount = amount;
        Currency = currency;
        PaymentMethod = paymentMethod;
        StripeChargeId = stripeChargeId;
        CompletedAt = DateTime.UtcNow;
    }
}
