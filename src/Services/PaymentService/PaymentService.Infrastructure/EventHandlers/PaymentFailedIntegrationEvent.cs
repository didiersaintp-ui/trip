using BuildingBlocks.EventBus.Abstractions;

namespace PaymentService.Infrastructure.EventHandlers;

/// <summary>
/// Integration event published when a payment fails
/// Booking Service subscribes to this to handle failed bookings
/// </summary>
public record PaymentFailedIntegrationEvent : IntegrationEvent
{
    public Guid PaymentId { get; init; }
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; }
    public string FailureReason { get; init; }
    public DateTime FailedAt { get; init; }

    public PaymentFailedIntegrationEvent(
        Guid paymentId,
        Guid bookingId,
        Guid userId,
        decimal amount,
        string currency,
        string failureReason)
    {
        PaymentId = paymentId;
        BookingId = bookingId;
        UserId = userId;
        Amount = amount;
        Currency = currency;
        FailureReason = failureReason;
        FailedAt = DateTime.UtcNow;
    }
}
