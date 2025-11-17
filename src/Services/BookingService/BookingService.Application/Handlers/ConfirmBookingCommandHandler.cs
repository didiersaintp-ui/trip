using AutoMapper;
using BookingService.Application.Commands;
using BookingService.Application.DTOs;
using BookingService.Domain.Events;
using BookingService.Domain.Repositories;
using MediatR;

namespace BookingService.Application.Handlers;

public class ConfirmBookingCommandHandler : IRequestHandler<ConfirmBookingCommand, BookingDto>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IMapper _mapper;
    private readonly IPublisher _publisher;

    public ConfirmBookingCommandHandler(
        IBookingRepository bookingRepository,
        IMapper mapper,
        IPublisher publisher)
    {
        _bookingRepository = bookingRepository;
        _mapper = mapper;
        _publisher = publisher;
    }

    public async Task<BookingDto> Handle(ConfirmBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetByIdAsync(request.BookingId, cancellationToken);

        if (booking == null)
            throw new InvalidOperationException($"Booking {request.BookingId} not found");

        // Confirm the booking (generates tickets)
        booking.Confirm(request.PaymentId);

        await _bookingRepository.UpdateAsync(booking, cancellationToken);
        await _bookingRepository.SaveChangesAsync(cancellationToken);

        // Publish domain event
        var bookingConfirmedEvent = new BookingConfirmedEvent(
            booking.Id,
            booking.UserId,
            booking.BookingReference,
            request.PaymentId,
            booking.ConfirmedAt!.Value,
            booking.DepartureTime,
            booking.Origin,
            booking.Destination,
            booking.Tickets.Count
        );
        await _publisher.Publish(bookingConfirmedEvent, cancellationToken);

        return _mapper.Map<BookingDto>(booking);
    }
}
