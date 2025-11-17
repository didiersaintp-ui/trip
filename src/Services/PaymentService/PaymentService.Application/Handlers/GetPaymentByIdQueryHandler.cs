using MediatR;
using PaymentService.Application.Queries;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Repositories;
using BuildingBlocks.Common.Results;
using Microsoft.Extensions.Logging;

namespace PaymentService.Application.Handlers;

/// <summary>
/// Handler for GetPaymentByIdQuery
/// </summary>
public class GetPaymentByIdQueryHandler : IRequestHandler<GetPaymentByIdQuery, Result<PaymentDto>>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILogger<GetPaymentByIdQueryHandler> _logger;

    public GetPaymentByIdQueryHandler(
        IPaymentRepository paymentRepository,
        ILogger<GetPaymentByIdQueryHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _logger = logger;
    }

    public async Task<Result<PaymentDto>> Handle(
        GetPaymentByIdQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken);

            if (payment == null)
            {
                return Result<PaymentDto>.Failure("Payment not found");
            }

            var dto = new PaymentDto
            {
                Id = payment.Id,
                BookingId = payment.BookingId,
                UserId = payment.UserId,
                Amount = payment.TotalAmount.Amount,
                Currency = payment.TotalAmount.Currency,
                RefundedAmount = payment.RefundedAmount.Amount,
                NetAmount = payment.NetAmount.Amount,
                PaymentMethod = payment.PaymentMethod.ToString(),
                Status = payment.Status.ToString(),
                StripeChargeId = payment.StripeChargeId,
                CardLast4 = payment.CardLast4,
                CardBrand = payment.CardBrand,
                ReceiptUrl = payment.ReceiptUrl,
                IdempotencyKey = payment.IdempotencyKey,
                CreatedAt = payment.CreatedAt,
                CompletedAt = payment.CompletedAt,
                FailedAt = payment.FailedAt,
                FailureReason = payment.FailureReason,
                Refunds = payment.Refunds.Select(r => new RefundDto
                {
                    Id = r.Id,
                    StripeRefundId = r.StripeRefundId,
                    PaymentId = r.PaymentId,
                    Amount = r.Amount.Amount,
                    Currency = r.Amount.Currency,
                    Reason = r.Reason.ToString(),
                    Notes = r.Notes,
                    Status = r.Status.ToString(),
                    InitiatedBy = r.InitiatedBy,
                    CreatedAt = r.CreatedAt,
                    ProcessedAt = r.ProcessedAt
                }).ToList()
            };

            return Result<PaymentDto>.Success(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving payment {PaymentId}", request.PaymentId);
            return Result<PaymentDto>.Failure("An error occurred while retrieving the payment");
        }
    }
}
