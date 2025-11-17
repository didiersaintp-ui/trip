using BookingService.Domain.ValueObjects;

namespace BookingService.Application.DTOs;

public class BookingDto
{
    public Guid Id { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid RouteId { get; set; }
    public BookingStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string Currency { get; set; } = "EUR";
    public Guid? PaymentId { get; set; }
    public string? CancellationReason { get; set; }
    public decimal? RefundAmount { get; set; }
    public List<PassengerDto> Passengers { get; set; } = new();
    public List<TicketDto> Tickets { get; set; } = new();
    public object? RouteDetails { get; set; } // Deserialized JSON
}

public class CreateBookingDto
{
    public Guid UserId { get; set; }
    public Guid RouteId { get; set; }
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public decimal TotalPrice { get; set; }
    public string Currency { get; set; } = "EUR";
    public string RouteDetailsJson { get; set; } = string.Empty;
    public List<CreatePassengerDto> Passengers { get; set; } = new();
}
