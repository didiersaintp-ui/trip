using MediatR;
using PaymentService.Application.Queries;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Repositories;
using BuildingBlocks.Common.Results;
using Microsoft.Extensions.Logging;

namespace PaymentService.Application.Handlers;

/// <summary>
/// Handler for GetPaymentsByBookingIdQuery
/// </summary>
public class GetPaymentsByBookingIdQueryHandler : IRequestHandler<GetPaymentsByBookingIdQuery, Result<PaymentDto>>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILogger<GetPaymentsByBookingIdQueryHandler> _logger;

    public GetPaymentsByBookingIdQueryHandler(
        IPaymentRepository paymentRepository,
        ILogger<GetPaymentsByBookingIdQueryHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _logger = logger;
    }

    public async Task<Result<PaymentDto>> Handle(
        GetPaymentsByBookingIdQuery request,
        CancellationToken cancellationToken)
    {
        try
        {
            var payment = await _paymentRepository.GetByBookingIdAsync(request.BookingId, cancellationToken);

            if (payment == null)
            {
                return Result<PaymentDto>.Failure("Payment not found for this booking");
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
            _logger.LogError(ex, "Error retrieving payment for booking {BookingId}", request.BookingId);
            return Result<PaymentDto>.Failure("An error occurred while retrieving the payment");
        }
    }
}
