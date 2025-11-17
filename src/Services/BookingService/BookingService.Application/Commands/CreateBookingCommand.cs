using BookingService.Application.DTOs;
using MediatR;

namespace BookingService.Application.Commands;

public class CreateBookingCommand : IRequest<BookingDto>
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
