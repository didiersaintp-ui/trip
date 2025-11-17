using MediatR;
using PaymentService.Application.DTOs;
using BuildingBlocks.Common.Results;

namespace PaymentService.Application.Queries;

/// <summary>
/// Query to get payment by booking ID
/// </summary>
public record GetPaymentsByBookingIdQuery : IRequest<Result<PaymentDto>>
{
    public Guid BookingId { get; init; }

    public GetPaymentsByBookingIdQuery(Guid bookingId)
    {
        BookingId = bookingId;
    }
}
