using AutoMapper;
using BookingService.Application.DTOs;
using BookingService.Application.Queries;
using BookingService.Domain.Repositories;
using BookingService.Domain.Services;
using MediatR;

namespace BookingService.Application.Handlers;

public class GetTicketQueryHandler : IRequestHandler<GetTicketQuery, TicketDto?>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly ITicketGeneratorService _ticketGenerator;
    private readonly IMapper _mapper;

    public GetTicketQueryHandler(
        IBookingRepository bookingRepository,
        ITicketGeneratorService ticketGenerator,
        IMapper mapper)
    {
        _bookingRepository = bookingRepository;
        _ticketGenerator = ticketGenerator;
        _mapper = mapper;
    }

    public async Task<TicketDto?> Handle(GetTicketQuery request, CancellationToken cancellationToken)
    {
        var booking = await _bookingRepository.GetByIdAsync(request.BookingId, cancellationToken);
        if (booking == null) return null;

        var ticket = request.PassengerId.HasValue
            ? booking.Tickets.FirstOrDefault(t => t.PassengerId == request.PassengerId.Value)
            : booking.Tickets.FirstOrDefault();

        if (ticket == null) return null;

        var ticketDto = _mapper.Map<TicketDto>(ticket);

        // Generate QR code image
        ticketDto.QrCodeImage = _ticketGenerator.GenerateQrCodeImage(ticket);

        // Generate wallet pass URLs (these would be actual URLs in production)
        ticketDto.AppleWalletPassUrl = $"/api/bookings/{booking.Id}/tickets/{ticket.Id}/apple-wallet";
        ticketDto.GoogleWalletPassUrl = $"/api/bookings/{booking.Id}/tickets/{ticket.Id}/google-wallet";

        return ticketDto;
    }
}
