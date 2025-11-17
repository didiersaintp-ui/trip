using MediatR;
using PaymentService.Application.DTOs;
using BuildingBlocks.Common.Results;

namespace PaymentService.Application.Commands;

/// <summary>
/// Command to refund a payment
/// </summary>
public record RefundPaymentCommand : IRequest<Result<RefundDto>>
{
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
    public Guid InitiatedBy { get; init; }
    public string? Notes { get; init; }
}
