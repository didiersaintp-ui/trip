using BookingService.Application.DTOs;
using MediatR;

namespace BookingService.Application.Queries;

public class GetTicketQuery : IRequest<TicketDto?>
{
    public Guid BookingId { get; set; }
    public Guid? PassengerId { get; set; }

    public GetTicketQuery(Guid bookingId, Guid? passengerId = null)
    {
        BookingId = bookingId;
        PassengerId = passengerId;
    }
}
