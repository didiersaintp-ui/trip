using MediatR;
using PaymentService.Application.Commands;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Repositories;
using PaymentService.Domain.Services;
using BuildingBlocks.Common.Results;
using BuildingBlocks.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace PaymentService.Application.Handlers;

/// <summary>
/// Handler for ConfirmPaymentCommand
/// </summary>
public class ConfirmPaymentCommandHandler : IRequestHandler<ConfirmPaymentCommand, Result<PaymentDto>>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentProcessorService _paymentProcessor;
    private readonly ILogger<ConfirmPaymentCommandHandler> _logger;

    public ConfirmPaymentCommandHandler(
        IPaymentRepository paymentRepository,
        IPaymentProcessorService paymentProcessor,
        ILogger<ConfirmPaymentCommandHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _paymentProcessor = paymentProcessor;
        _logger = logger;
    }

    public async Task<Result<PaymentDto>> Handle(
        ConfirmPaymentCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Get payment by Stripe Payment Intent ID
            var payment = await _paymentRepository.GetByStripePaymentIntentIdAsync(
                request.PaymentIntentId,
                cancellationToken);

            if (payment == null)
            {
                return Result<PaymentDto>.Failure("Payment not found");
            }

            // Confirm payment with Stripe
            var confirmResult = await _paymentProcessor.ConfirmPaymentAsync(
                request.PaymentIntentId,
                cancellationToken);

            if (!confirmResult.IsSuccessful)
            {
                _logger.LogError(
                    "Failed to confirm payment {PaymentId}: {Error}",
                    payment.Id,
                    confirmResult.ErrorMessage);

                payment.MarkAsFailed(confirmResult.ErrorMessage ?? "Payment confirmation failed");
                await _paymentRepository.UpdateAsync(payment, cancellationToken);
                await _paymentRepository.SaveChangesAsync(cancellationToken);

                return Result<PaymentDto>.Failure(confirmResult.ErrorMessage ?? "Payment confirmation failed");
            }

            // Update payment as completed
            payment.MarkAsCompleted(
                confirmResult.ChargeId!,
                confirmResult.CardLast4,
                confirmResult.CardBrand,
                confirmResult.ReceiptUrl);

            await _paymentRepository.UpdateAsync(payment, cancellationToken);
            await _paymentRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Payment confirmed successfully: {PaymentId} for booking {BookingId}",
                payment.Id,
                payment.BookingId);

            return Result<PaymentDto>.Success(MapToDto(payment));
        }
        catch (BusinessRuleException ex)
        {
            _logger.LogError(ex, "Business rule violation while confirming payment");
            return Result<PaymentDto>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while confirming payment");
            return Result<PaymentDto>.Failure("An unexpected error occurred");
        }
    }

    private static PaymentDto MapToDto(Domain.Entities.Payment payment)
    {
        return new PaymentDto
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
    }
}
