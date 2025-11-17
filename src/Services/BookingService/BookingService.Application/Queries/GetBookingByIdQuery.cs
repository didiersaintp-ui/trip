using BookingService.Application.DTOs;
using MediatR;

namespace BookingService.Application.Queries;

public class GetBookingByIdQuery : IRequest<BookingDto?>
{
    public Guid BookingId { get; set; }

    public GetBookingByIdQuery(Guid bookingId)
    {
        BookingId = bookingId;
    }
}
