using AutoMapper;
using BookingService.Application.Commands;
using BookingService.Application.DTOs;
using BookingService.Domain.Events;
using BookingService.Domain.Repositories;
using MediatR;

namespace BookingService.Application.Handlers;

public class CancelBookingCommandHandler : IRequestHandler<CancelBookingCommand, BookingDto>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IMapper _mapper;
    private readonly IPublisher _publisher;

    public CancelBookingCommandHandler(
        IBookingRepository bookingRepository,
        IMapper mapper,
        IPublisher publisher)
    {
        _bookingRepository = bookingRepository;
        _mapper = mapper;
        _publisher = publisher;
    }

    public async Task<BookingDto> Handle(CancelBookingCommand request, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetByIdAsync(request.BookingId, cancellationToken);

        if (booking == null)
            throw new InvalidOperationException($"Booking {request.BookingId} not found");

        booking.Cancel(request.Reason);

        await _bookingRepository.UpdateAsync(booking, cancellationToken);
        await _bookingRepository.SaveChangesAsync(cancellationToken);

        // Publish domain event
        var bookingCancelledEvent = new BookingCancelledEvent(
            booking.Id,
            booking.UserId,
            booking.BookingReference,
            booking.CancelledAt!.Value,
            request.Reason,
            booking.RefundAmount,
            booking.PaymentId
        );
        await _publisher.Publish(bookingCancelledEvent, cancellationToken);

        return _mapper.Map<BookingDto>(booking);
    }
}
