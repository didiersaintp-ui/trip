namespace BookingService.Domain.Events;

/// <summary>
/// Domain event raised when a booking is confirmed after payment
/// </summary>
public class BookingConfirmedEvent
{
    public Guid BookingId { get; }
    public Guid UserId { get; }
    public string BookingReference { get; }
    public Guid PaymentId { get; }
    public DateTime ConfirmedAt { get; }
    public DateTime DepartureTime { get; }
    public string Origin { get; }
    public string Destination { get; }
    public int TicketCount { get; }

    public BookingConfirmedEvent(
        Guid bookingId,
        Guid userId,
        string bookingReference,
        Guid paymentId,
        DateTime confirmedAt,
        DateTime departureTime,
        string origin,
        string destination,
        int ticketCount)
    {
        BookingId = bookingId;
        UserId = userId;
        BookingReference = bookingReference;
        PaymentId = paymentId;
        ConfirmedAt = confirmedAt;
        DepartureTime = departureTime;
        Origin = origin;
        Destination = destination;
        TicketCount = ticketCount;
    }
}
