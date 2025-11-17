using MediatR;
using BuildingBlocks.Common.Results;

namespace PaymentService.Application.Commands;

/// <summary>
/// Command to cancel a payment
/// </summary>
public record CancelPaymentCommand : IRequest<Result<bool>>
{
    public Guid PaymentId { get; init; }
}
