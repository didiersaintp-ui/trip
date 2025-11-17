namespace BookingService.Domain.Events;

/// <summary>
/// Domain event raised when a booking is created
/// </summary>
public class BookingCreatedEvent
{
    public Guid BookingId { get; }
    public Guid UserId { get; }
    public string BookingReference { get; }
    public DateTime CreatedAt { get; }
    public DateTime ExpiresAt { get; }
    public decimal TotalPrice { get; }
    public string Currency { get; }
    public int PassengerCount { get; }

    public BookingCreatedEvent(
        Guid bookingId,
        Guid userId,
        string bookingReference,
        DateTime createdAt,
        DateTime expiresAt,
        decimal totalPrice,
        string currency,
        int passengerCount)
    {
        BookingId = bookingId;
        UserId = userId;
        BookingReference = bookingReference;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        TotalPrice = totalPrice;
        Currency = currency;
        PassengerCount = passengerCount;
    }
}
