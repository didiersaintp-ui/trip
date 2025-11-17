using AutoMapper;
using BookingService.Application.DTOs;
using BookingService.Application.Queries;
using BookingService.Domain.Repositories;
using MediatR;

namespace BookingService.Application.Handlers;

public class GetBookingByIdQueryHandler : IRequestHandler<GetBookingByIdQuery, BookingDto?>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IMapper _mapper;

    public GetBookingByIdQueryHandler(IBookingRepository bookingRepository, IMapper mapper)
    {
        _bookingRepository = bookingRepository;
        _mapper = mapper;
    }

    public async Task<BookingDto?> Handle(GetBookingByIdQuery request, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetByIdAsync(request.BookingId, cancellationToken);
        return booking == null ? null : _mapper.Map<BookingDto>(booking);
    }
}
