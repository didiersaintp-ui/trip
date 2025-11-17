using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Domain.Repositories;
using PaymentService.Domain.ValueObjects;
using Stripe;

namespace PaymentService.Infrastructure.Stripe;

/// <summary>
/// Handles Stripe webhook events
/// Validates webhook signatures and processes events
/// </summary>
public class StripeWebhookHandler
{
    private readonly StripeConfiguration _config;
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILogger<StripeWebhookHandler> _logger;

    public StripeWebhookHandler(
        IOptions<StripeConfiguration> config,
        IPaymentRepository paymentRepository,
        ILogger<StripeWebhookHandler> logger)
    {
        _config = config.Value;
        _paymentRepository = paymentRepository;
        _logger = logger;
    }

    /// <summary>
    /// Construct and validate webhook event from request
    /// IMPORTANT: This validates the webhook signature to prevent spoofing
    /// </summary>
    public Event? ConstructEvent(string json, string stripeSignature)
    {
        try
        {
            var stripeEvent = EventUtility.ConstructEvent(
                json,
                stripeSignature,
                _config.WebhookSecret,
                throwOnApiVersionMismatch: false);

            _logger.LogInformation(
                "Webhook event received and validated: {EventType}, {EventId}",
                stripeEvent.Type,
                stripeEvent.Id);

            return stripeEvent;
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Invalid webhook signature");
            return null;
        }
    }

    /// <summary>
    /// Process webhook event
    /// </summary>
    public async Task<bool> HandleEventAsync(Event stripeEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            return stripeEvent.Type switch
            {
                // Payment Intent events
                Events.PaymentIntentSucceeded => await HandlePaymentIntentSucceededAsync(stripeEvent, cancellationToken),
                Events.PaymentIntentPaymentFailed => await HandlePaymentIntentFailedAsync(stripeEvent, cancellationToken),
                Events.PaymentIntentCanceled => await HandlePaymentIntentCancelledAsync(stripeEvent, cancellationToken),
                Events.PaymentIntentProcessing => await HandlePaymentIntentProcessingAsync(stripeEvent, cancellationToken),
                Events.PaymentIntentRequiresAction => await HandlePaymentIntentRequiresActionAsync(stripeEvent, cancellationToken),

                // Charge events (for additional confirmation)
                Events.ChargeSucceeded => await HandleChargeSucceededAsync(stripeEvent, cancellationToken),
                Events.ChargeFailed => await HandleChargeFailedAsync(stripeEvent, cancellationToken),
                Events.ChargeRefunded => await HandleChargeRefundedAsync(stripeEvent, cancellationToken),

                // Refund events
                Events.ChargeRefundUpdated => await HandleRefundUpdatedAsync(stripeEvent, cancellationToken),

                // Unhandled event types - just log
                _ => LogUnhandledEvent(stripeEvent)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling webhook event {EventType}", stripeEvent.Type);
            return false;
        }
    }

    private async Task<bool> HandlePaymentIntentSucceededAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return false;

        _logger.LogInformation("Processing payment_intent.succeeded for {PaymentIntentId}", paymentIntent.Id);

        var payment = await _paymentRepository.GetByStripePaymentIntentIdAsync(
            paymentIntent.Id,
            cancellationToken);

        if (payment == null)
        {
            _logger.LogWarning("Payment not found for payment intent {PaymentIntentId}", paymentIntent.Id);
            return false;
        }

        // Get charge details
        var charge = paymentIntent.Charges?.Data?.FirstOrDefault();
        if (charge == null)
        {
            _logger.LogWarning("No charge found for payment intent {PaymentIntentId}", paymentIntent.Id);
            return false;
        }

        // Update payment as completed
        payment.MarkAsCompleted(
            charge.Id,
            charge.PaymentMethodDetails?.Card?.Last4,
            charge.PaymentMethodDetails?.Card?.Brand,
            charge.ReceiptUrl);

        await _paymentRepository.UpdateAsync(payment, cancellationToken);
        await _paymentRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment {PaymentId} marked as completed", payment.Id);
        return true;
    }

    private async Task<bool> HandlePaymentIntentFailedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return false;

        _logger.LogInformation("Processing payment_intent.payment_failed for {PaymentIntentId}", paymentIntent.Id);

        var payment = await _paymentRepository.GetByStripePaymentIntentIdAsync(
            paymentIntent.Id,
            cancellationToken);

        if (payment == null)
        {
            _logger.LogWarning("Payment not found for payment intent {PaymentIntentId}", paymentIntent.Id);
            return false;
        }

        var errorMessage = paymentIntent.LastPaymentError?.Message ?? "Payment failed";
        payment.MarkAsFailed(errorMessage);

        await _paymentRepository.UpdateAsync(payment, cancellationToken);
        await _paymentRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment {PaymentId} marked as failed: {Error}", payment.Id, errorMessage);
        return true;
    }

    private async Task<bool> HandlePaymentIntentCancelledAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return false;

        _logger.LogInformation("Processing payment_intent.canceled for {PaymentIntentId}", paymentIntent.Id);

        var payment = await _paymentRepository.GetByStripePaymentIntentIdAsync(
            paymentIntent.Id,
            cancellationToken);

        if (payment == null)
        {
            _logger.LogWarning("Payment not found for payment intent {PaymentIntentId}", paymentIntent.Id);
            return false;
        }

        payment.UpdateStatus(PaymentStatus.Cancelled);

        await _paymentRepository.UpdateAsync(payment, cancellationToken);
        await _paymentRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment {PaymentId} marked as cancelled", payment.Id);
        return true;
    }

    private async Task<bool> HandlePaymentIntentProcessingAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return false;

        _logger.LogInformation("Processing payment_intent.processing for {PaymentIntentId}", paymentIntent.Id);

        var payment = await _paymentRepository.GetByStripePaymentIntentIdAsync(
            paymentIntent.Id,
            cancellationToken);

        if (payment == null)
        {
            _logger.LogWarning("Payment not found for payment intent {PaymentIntentId}", paymentIntent.Id);
            return false;
        }

        payment.UpdateStatus(PaymentStatus.Processing);

        await _paymentRepository.UpdateAsync(payment, cancellationToken);
        await _paymentRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task<bool> HandlePaymentIntentRequiresActionAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var paymentIntent = stripeEvent.Data.Object as PaymentIntent;
        if (paymentIntent == null) return false;

        _logger.LogInformation("Processing payment_intent.requires_action for {PaymentIntentId}", paymentIntent.Id);

        var payment = await _paymentRepository.GetByStripePaymentIntentIdAsync(
            paymentIntent.Id,
            cancellationToken);

        if (payment == null)
        {
            _logger.LogWarning("Payment not found for payment intent {PaymentIntentId}", paymentIntent.Id);
            return false;
        }

        payment.UpdateStatus(PaymentStatus.RequiresAction);

        await _paymentRepository.UpdateAsync(payment, cancellationToken);
        await _paymentRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task<bool> HandleChargeSucceededAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var charge = stripeEvent.Data.Object as Charge;
        if (charge == null) return false;

        _logger.LogInformation("Processing charge.succeeded for {ChargeId}", charge.Id);

        // Update card details if we have them
        if (charge.PaymentIntentId != null)
        {
            var payment = await _paymentRepository.GetByStripePaymentIntentIdAsync(
                charge.PaymentIntentId,
                cancellationToken);

            if (payment != null && charge.PaymentMethodDetails?.Card != null)
            {
                payment.UpdateCardDetails(
                    charge.PaymentMethodDetails.Card.Last4 ?? string.Empty,
                    charge.PaymentMethodDetails.Card.Brand ?? string.Empty);

                await _paymentRepository.UpdateAsync(payment, cancellationToken);
                await _paymentRepository.SaveChangesAsync(cancellationToken);
            }
        }

        return true;
    }

    private Task<bool> HandleChargeFailedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var charge = stripeEvent.Data.Object as Charge;
        if (charge == null) return Task.FromResult(false);

        _logger.LogInformation("Processing charge.failed for {ChargeId}", charge.Id);
        // Already handled by payment_intent.payment_failed
        return Task.FromResult(true);
    }

    private Task<bool> HandleChargeRefundedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var charge = stripeEvent.Data.Object as Charge;
        if (charge == null) return Task.FromResult(false);

        _logger.LogInformation("Processing charge.refunded for {ChargeId}", charge.Id);
        // Refunds are created explicitly by our service, so this is just informational
        return Task.FromResult(true);
    }

    private Task<bool> HandleRefundUpdatedAsync(Event stripeEvent, CancellationToken cancellationToken)
    {
        var refund = stripeEvent.Data.Object as Refund;
        if (refund == null) return Task.FromResult(false);

        _logger.LogInformation("Processing charge.refund.updated for {RefundId}, status: {Status}",
            refund.Id, refund.Status);

        // Could update refund status if needed
        return Task.FromResult(true);
    }

    private bool LogUnhandledEvent(Event stripeEvent)
    {
        _logger.LogInformation("Unhandled webhook event type: {EventType}", stripeEvent.Type);
        return true;
    }
}
