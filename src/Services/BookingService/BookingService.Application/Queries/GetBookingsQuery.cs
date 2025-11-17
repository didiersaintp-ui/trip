using BookingService.Application.DTOs;
using MediatR;

namespace BookingService.Application.Queries;

public class GetBookingsQuery : IRequest<IEnumerable<BookingDto>>
{
    public Guid? UserId { get; set; }

    public GetBookingsQuery(Guid? userId = null)
    {
        UserId = userId;
    }
}
