using MediatR;
using PaymentService.Application.DTOs;
using BuildingBlocks.Common.Results;

namespace PaymentService.Application.Commands;

/// <summary>
/// Command to create a payment intent
/// </summary>
public record CreatePaymentIntentCommand : IRequest<Result<PaymentIntentDto>>
{
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "EUR";
    public string PaymentMethod { get; init; } = "Card";
    public string IdempotencyKey { get; init; } = string.Empty;
    public Dictionary<string, string>? Metadata { get; init; }
}
