using MediatR;
using PaymentService.Application.DTOs;
using BuildingBlocks.Common.Results;

namespace PaymentService.Application.Commands;

/// <summary>
/// Command to confirm a payment
/// </summary>
public record ConfirmPaymentCommand : IRequest<Result<PaymentDto>>
{
    public string PaymentIntentId { get; init; } = string.Empty;
}
