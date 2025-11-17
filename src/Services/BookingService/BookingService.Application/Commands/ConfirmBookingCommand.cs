using BookingService.Application.DTOs;
using MediatR;

namespace BookingService.Application.Commands;

public class ConfirmBookingCommand : IRequest<BookingDto>
{
    public Guid BookingId { get; set; }
    public Guid PaymentId { get; set; }

    public ConfirmBookingCommand(Guid bookingId, Guid paymentId)
    {
        BookingId = bookingId;
        PaymentId = paymentId;
    }
}
