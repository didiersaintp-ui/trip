using MediatR;
using PaymentService.Application.DTOs;
using BuildingBlocks.Common.Results;

namespace PaymentService.Application.Queries;

/// <summary>
/// Query to get a payment by ID
/// </summary>
public record GetPaymentByIdQuery : IRequest<Result<PaymentDto>>
{
    public Guid PaymentId { get; init; }

    public GetPaymentByIdQuery(Guid paymentId)
    {
        PaymentId = paymentId;
    }
}
