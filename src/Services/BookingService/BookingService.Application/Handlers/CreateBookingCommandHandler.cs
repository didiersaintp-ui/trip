using AutoMapper;
using BookingService.Application.Commands;
using BookingService.Application.DTOs;
using BookingService.Domain.Entities;
using BookingService.Domain.Events;
using BookingService.Domain.Repositories;
using MediatR;

namespace BookingService.Application.Handlers;

public class CreateBookingCommandHandler : IRequestHandler<CreateBookingCommand, BookingDto>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IMapper _mapper;
    private readonly IPublisher _publisher;

    public CreateBookingCommandHandler(
        IBookingRepository bookingRepository,
        IMapper mapper,
        IPublisher publisher)
    {
        _bookingRepository = bookingRepository;
        _mapper = mapper;
        _publisher = publisher;
    }

    public async Task<BookingDto> Handle(CreateBookingCommand request, CancellationToken cancellationToken)
    {
        // Create booking entity
        var booking = new Booking(
            request.UserId,
            request.RouteId,
            request.DepartureTime,
            request.ArrivalTime,
            request.Origin,
            request.Destination,
            request.TotalPrice,
            request.Currency,
            request.RouteDetailsJson
        );

        // Add passengers
        foreach (var passengerDto in request.Passengers)
        {
            var passenger = _mapper.Map<Passenger>(passengerDto);
            booking.AddPassenger(passenger);
        }

        // Save to repository
        await _bookingRepository.AddAsync(booking, cancellationToken);
        await _bookingRepository.SaveChangesAsync(cancellationToken);

        // Publish domain event
        var bookingCreatedEvent = new BookingCreatedEvent(
            booking.Id,
            booking.UserId,
            booking.BookingReference,
            booking.CreatedAt,
            booking.ExpiresAt,
            booking.TotalPrice,
            booking.Currency,
            booking.Passengers.Count
        );
        await _publisher.Publish(bookingCreatedEvent, cancellationToken);

        return _mapper.Map<BookingDto>(booking);
    }
}
