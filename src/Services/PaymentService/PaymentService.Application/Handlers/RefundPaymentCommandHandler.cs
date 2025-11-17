using MediatR;
using PaymentService.Application.Commands;
using PaymentService.Application.DTOs;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Repositories;
using PaymentService.Domain.Services;
using PaymentService.Domain.ValueObjects;
using BuildingBlocks.Common.Results;
using BuildingBlocks.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace PaymentService.Application.Handlers;

/// <summary>
/// Handler for RefundPaymentCommand
/// </summary>
public class RefundPaymentCommandHandler : IRequestHandler<RefundPaymentCommand, Result<RefundDto>>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentProcessorService _paymentProcessor;
    private readonly ILogger<RefundPaymentCommandHandler> _logger;

    public RefundPaymentCommandHandler(
        IPaymentRepository paymentRepository,
        IPaymentProcessorService paymentProcessor,
        ILogger<RefundPaymentCommandHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _paymentProcessor = paymentProcessor;
        _logger = logger;
    }

    public async Task<Result<RefundDto>> Handle(
        RefundPaymentCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Get payment
            var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken);

            if (payment == null)
            {
                return Result<RefundDto>.Failure("Payment not found");
            }

            if (payment.StripeChargeId == null)
            {
                return Result<RefundDto>.Failure("Payment has no associated charge");
            }

            // Parse refund reason
            if (!Enum.TryParse<RefundReason>(request.Reason, true, out var refundReason))
            {
                return Result<RefundDto>.Failure("Invalid refund reason");
            }

            // Create money value object
            var refundAmount = Money.Create(request.Amount, payment.TotalAmount.Currency);

            // Create refund with Stripe
            var refundResult = await _paymentProcessor.CreateRefundAsync(
                payment.StripeChargeId,
                refundAmount,
                refundReason,
                request.Notes,
                cancellationToken);

            if (refundResult.ErrorMessage != null)
            {
                _logger.LogError(
                    "Failed to create refund for payment {PaymentId}: {Error}",
                    payment.Id,
                    refundResult.ErrorMessage);
                return Result<RefundDto>.Failure(refundResult.ErrorMessage);
            }

            // Process refund in domain
            var refund = payment.ProcessRefund(
                refundAmount,
                refundReason,
                request.InitiatedBy,
                refundResult.RefundId,
                request.Notes);

            // Mark refund as succeeded
            refund.MarkAsSucceeded();

            // Update payment
            await _paymentRepository.UpdateAsync(payment, cancellationToken);
            await _paymentRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Refund processed successfully: {RefundId} for payment {PaymentId}, amount: {Amount}",
                refund.Id,
                payment.Id,
                refundAmount);

            return Result<RefundDto>.Success(new RefundDto
            {
                Id = refund.Id,
                StripeRefundId = refund.StripeRefundId,
                PaymentId = refund.PaymentId,
                Amount = refund.Amount.Amount,
                Currency = refund.Amount.Currency,
                Reason = refund.Reason.ToString(),
                Notes = refund.Notes,
                Status = refund.Status.ToString(),
                InitiatedBy = refund.InitiatedBy,
                CreatedAt = refund.CreatedAt,
                ProcessedAt = refund.ProcessedAt
            });
        }
        catch (BusinessRuleException ex)
        {
            _logger.LogError(ex, "Business rule violation while processing refund");
            return Result<RefundDto>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while processing refund");
            return Result<RefundDto>.Failure("An unexpected error occurred");
        }
    }
}
