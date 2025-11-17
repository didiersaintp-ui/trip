using BuildingBlocks.EventBus.Abstractions;

namespace PaymentService.Infrastructure.EventHandlers;

/// <summary>
/// Integration event published by Booking Service when a booking is created
/// Payment Service subscribes to this event to prepare for payment
/// </summary>
public record BookingCreatedIntegrationEvent : IntegrationEvent
{
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "EUR";
    public DateTime BookingDate { get; init; }
    public Dictionary<string, string>? BookingMetadata { get; init; }

    public BookingCreatedIntegrationEvent(
        Guid bookingId,
        Guid userId,
        decimal totalAmount,
        string currency,
        DateTime bookingDate,
        Dictionary<string, string>? bookingMetadata = null)
    {
        BookingId = bookingId;
        UserId = userId;
        TotalAmount = totalAmount;
        Currency = currency;
        BookingDate = bookingDate;
        BookingMetadata = bookingMetadata;
    }
}
