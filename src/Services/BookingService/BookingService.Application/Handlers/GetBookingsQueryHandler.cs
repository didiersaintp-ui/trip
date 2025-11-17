using AutoMapper;
using BookingService.Application.DTOs;
using BookingService.Application.Queries;
using BookingService.Domain.Repositories;
using MediatR;

namespace BookingService.Application.Handlers;

public class GetBookingsQueryHandler : IRequestHandler<GetBookingsQuery, IEnumerable<BookingDto>>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IMapper _mapper;

    public GetBookingsQueryHandler(IBookingRepository bookingRepository, IMapper mapper)
    {
        _bookingRepository = bookingRepository;
        _mapper = mapper;
    }

    public async Task<IEnumerable<BookingDto>> Handle(GetBookingsQuery request, CancellationToken cancellationToken)
    {
        var bookings = request.UserId.HasValue
            ? await _bookingRepository.GetByUserIdAsync(request.UserId.Value, cancellationToken)
            : new List<Domain.Entities.Booking>();

        return _mapper.Map<IEnumerable<BookingDto>>(bookings);
    }
}
