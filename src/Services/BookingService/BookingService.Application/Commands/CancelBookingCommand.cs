using BookingService.Application.DTOs;
using MediatR;

namespace BookingService.Application.Commands;

public class CancelBookingCommand : IRequest<BookingDto>
{
    public Guid BookingId { get; set; }
    public string Reason { get; set; } = string.Empty;

    public CancelBookingCommand(Guid bookingId, string reason)
    {
        BookingId = bookingId;
        Reason = reason;
    }
}
