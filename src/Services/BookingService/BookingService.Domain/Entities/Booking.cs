using BookingService.Domain.ValueObjects;

namespace BookingService.Domain.Entities;

/// <summary>
/// Aggregate root for booking domain
/// Represents a complete booking for a multimodal journey
/// </summary>
public class Booking
{
    public Guid Id { get; private set; }
    public string BookingReference { get; private set; }
    public Guid UserId { get; private set; }
    public Guid RouteId { get; private set; }
    public BookingStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime DepartureTime { get; private set; }
    public DateTime ArrivalTime { get; private set; }
    public string Origin { get; private set; }
    public string Destination { get; private set; }
    public decimal TotalPrice { get; private set; }
    public string Currency { get; private set; }
    public Guid? PaymentId { get; private set; }
    public string? CancellationReason { get; private set; }
    public decimal? RefundAmount { get; private set; }

    // Route details (JSON serialized)
    public string RouteDetailsJson { get; private set; }

    // Collections
    private readonly List<Passenger> _passengers = new();
    private readonly List<Ticket> _tickets = new();

    public IReadOnlyCollection<Passenger> Passengers => _passengers.AsReadOnly();
    public IReadOnlyCollection<Ticket> Tickets => _tickets.AsReadOnly();

    private Booking() { } // EF Core

    public Booking(
        Guid userId,
        Guid routeId,
        DateTime departureTime,
        DateTime arrivalTime,
        string origin,
        string destination,
        decimal totalPrice,
        string currency,
        string routeDetailsJson)
    {
        Id = Guid.NewGuid();
        BookingReference = GenerateBookingReference();
        UserId = userId;
        RouteId = routeId;
        Status = BookingStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.AddMinutes(15); // 15 minutes to complete payment
        DepartureTime = departureTime;
        ArrivalTime = arrivalTime;
        Origin = origin ?? throw new ArgumentNullException(nameof(origin));
        Destination = destination ?? throw new ArgumentNullException(nameof(destination));
        TotalPrice = totalPrice;
        Currency = currency ?? "EUR";
        RouteDetailsJson = routeDetailsJson ?? throw new ArgumentNullException(nameof(routeDetailsJson));

        Validate();
    }

    public void AddPassenger(Passenger passenger)
    {
        if (passenger == null)
            throw new ArgumentNullException(nameof(passenger));

        if (Status != BookingStatus.Pending)
            throw new InvalidOperationException("Cannot add passengers to a non-pending booking");

        _passengers.Add(passenger);
    }

    public void Confirm(Guid paymentId)
    {
        if (Status != BookingStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm booking with status {Status}");

        if (DateTime.UtcNow > ExpiresAt)
            throw new InvalidOperationException("Booking has expired");

        Status = BookingStatus.Confirmed;
        ConfirmedAt = DateTime.UtcNow;
        PaymentId = paymentId;

        // Generate tickets for all passengers
        GenerateTickets();
    }

    public void Cancel(string reason)
    {
        if (Status == BookingStatus.Cancelled)
            throw new InvalidOperationException("Booking is already cancelled");

        if (Status == BookingStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed booking");

        var previousStatus = Status;
        Status = BookingStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
        CancellationReason = reason;

        // Calculate refund based on cancellation policy
        if (previousStatus == BookingStatus.Confirmed)
        {
            RefundAmount = CalculateRefund();
        }
    }

    public void MarkAsCompleted()
    {
        if (Status != BookingStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed bookings can be completed");

        if (DateTime.UtcNow < ArrivalTime)
            throw new InvalidOperationException("Cannot complete booking before arrival time");

        Status = BookingStatus.Completed;
        CompletedAt = DateTime.UtcNow;
    }

    public void MarkAsExpired()
    {
        if (Status != BookingStatus.Pending)
            throw new InvalidOperationException("Only pending bookings can expire");

        Status = BookingStatus.Expired;
    }

    public bool IsExpired()
    {
        return Status == BookingStatus.Pending && DateTime.UtcNow > ExpiresAt;
    }

    private void GenerateTickets()
    {
        foreach (var passenger in _passengers)
        {
            var ticket = new Ticket(
                Id,
                passenger.Id,
                DepartureTime,
                ArrivalTime.AddHours(24) // Ticket valid until 24h after arrival
            );
            _tickets.Add(ticket);
        }
    }

    private decimal CalculateRefund()
    {
        var hoursUntilDeparture = (DepartureTime - DateTime.UtcNow).TotalHours;

        // Cancellation policy:
        // - More than 24h before: 90% refund
        // - 12-24h before: 50% refund
        // - 6-12h before: 25% refund
        // - Less than 6h: No refund
        return hoursUntilDeparture switch
        {
            > 24 => TotalPrice * 0.90m,
            > 12 => TotalPrice * 0.50m,
            > 6 => TotalPrice * 0.25m,
            _ => 0m
        };
    }

    private string GenerateBookingReference()
    {
        // Format: BK-YYYYMMDD-XXXXX (e.g., BK-20231215-A1B2C)
        var date = DateTime.UtcNow.ToString("yyyyMMdd");
        var random = Guid.NewGuid().ToString("N").Substring(0, 5).ToUpper();
        return $"BK-{date}-{random}";
    }

    private void Validate()
    {
        if (DepartureTime <= DateTime.UtcNow)
            throw new ArgumentException("Departure time must be in the future", nameof(DepartureTime));

        if (ArrivalTime <= DepartureTime)
            throw new ArgumentException("Arrival time must be after departure time", nameof(ArrivalTime));

        if (TotalPrice < 0)
            throw new ArgumentException("Total price cannot be negative", nameof(TotalPrice));

        if (string.IsNullOrWhiteSpace(Origin))
            throw new ArgumentException("Origin is required", nameof(Origin));

        if (string.IsNullOrWhiteSpace(Destination))
            throw new ArgumentException("Destination is required", nameof(Destination));
    }
}
