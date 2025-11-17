using MediatR;
using PaymentService.Application.Commands;
using PaymentService.Domain.Repositories;
using PaymentService.Domain.Services;
using BuildingBlocks.Common.Results;
using BuildingBlocks.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace PaymentService.Application.Handlers;

/// <summary>
/// Handler for CancelPaymentCommand
/// </summary>
public class CancelPaymentCommandHandler : IRequestHandler<CancelPaymentCommand, Result<bool>>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentProcessorService _paymentProcessor;
    private readonly ILogger<CancelPaymentCommandHandler> _logger;

    public CancelPaymentCommandHandler(
        IPaymentRepository paymentRepository,
        IPaymentProcessorService paymentProcessor,
        ILogger<CancelPaymentCommandHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _paymentProcessor = paymentProcessor;
        _logger = logger;
    }

    public async Task<Result<bool>> Handle(
        CancelPaymentCommand request,
        CancellationToken cancellationToken)
    {
        try
        {
            // Get payment
            var payment = await _paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken);

            if (payment == null)
            {
                return Result<bool>.Failure("Payment not found");
            }

            // Cancel payment intent with Stripe
            var cancelled = await _paymentProcessor.CancelPaymentIntentAsync(
                payment.PaymentIntent.StripePaymentIntentId,
                cancellationToken);

            if (!cancelled)
            {
                _logger.LogError("Failed to cancel payment intent {PaymentIntentId}",
                    payment.PaymentIntent.StripePaymentIntentId);
                return Result<bool>.Failure("Failed to cancel payment with payment provider");
            }

            // Cancel payment in domain
            payment.Cancel();

            await _paymentRepository.UpdateAsync(payment, cancellationToken);
            await _paymentRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Payment cancelled successfully: {PaymentId} for booking {BookingId}",
                payment.Id,
                payment.BookingId);

            return Result<bool>.Success(true);
        }
        catch (BusinessRuleException ex)
        {
            _logger.LogError(ex, "Business rule violation while cancelling payment");
            return Result<bool>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while cancelling payment");
            return Result<bool>.Failure("An unexpected error occurred");
        }
    }
}
