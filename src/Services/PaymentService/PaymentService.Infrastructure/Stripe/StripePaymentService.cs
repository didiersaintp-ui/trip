using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Services;
using PaymentService.Domain.ValueObjects;
using Stripe;
using Polly;
using Polly.Retry;

namespace PaymentService.Infrastructure.Stripe;

/// <summary>
/// Stripe payment processor service implementation
/// Handles all interactions with Stripe API
/// </summary>
public class StripePaymentService : IPaymentProcessorService
{
    private readonly StripeConfiguration _config;
    private readonly ILogger<StripePaymentService> _logger;
    private readonly AsyncRetryPolicy _retryPolicy;

    public StripePaymentService(
        IOptions<StripeConfiguration> config,
        ILogger<StripePaymentService> logger)
    {
        _config = config.Value;
        _logger = logger;

        // Configure Stripe API key
        StripeConfiguration.ApiKey = _config.SecretKey;

        // Configure retry policy with exponential backoff
        _retryPolicy = Policy
            .Handle<StripeException>(ex => IsTransientError(ex))
            .WaitAndRetryAsync(
                _config.MaxRetryAttempts,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                (exception, timeSpan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "Retry {RetryCount} after {TimeSpan}s due to: {Exception}",
                        retryCount,
                        timeSpan.TotalSeconds,
                        exception.Message);
                });
    }

    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(
        Money amount,
        PaymentMethod paymentMethod,
        Guid bookingId,
        Guid userId,
        string idempotencyKey,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Creating Stripe payment intent for booking {BookingId}, amount: {Amount}",
                bookingId,
                amount);

            var options = new PaymentIntentCreateOptions
            {
                Amount = amount.ToSmallestUnit(),
                Currency = amount.Currency.ToLowerInvariant(),
                PaymentMethodTypes = new List<string> { paymentMethod.ToStripePaymentMethodType() },
                Metadata = metadata ?? new Dictionary<string, string>(),
                Description = $"Payment for booking {bookingId}",

                // Enable automatic payment methods
                AutomaticPaymentMethods = paymentMethod == PaymentMethod.Card
                    ? new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true }
                    : null,

                // Capture method - automatic for immediate capture
                CaptureMethod = "automatic",

                // Confirmation method - manual (client confirms on frontend)
                ConfirmationMethod = "manual"
            };

            // Add custom metadata
            options.Metadata["booking_id"] = bookingId.ToString();
            options.Metadata["user_id"] = userId.ToString();

            var requestOptions = new RequestOptions
            {
                IdempotencyKey = idempotencyKey
            };

            var service = new PaymentIntentService();
            var paymentIntent = await _retryPolicy.ExecuteAsync(async () =>
                await service.CreateAsync(options, requestOptions, cancellationToken));

            _logger.LogInformation(
                "Stripe payment intent created: {PaymentIntentId}, status: {Status}",
                paymentIntent.Id,
                paymentIntent.Status);

            return new PaymentIntentResult(
                paymentIntent.Id,
                paymentIntent.ClientSecret,
                PaymentStatusExtensions.FromStripeStatus(paymentIntent.Status));
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe error creating payment intent: {Error}", ex.Message);
            return new PaymentIntentResult(
                string.Empty,
                string.Empty,
                PaymentStatus.Failed,
                $"Stripe error: {ex.StripeError?.Message ?? ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating payment intent");
            return new PaymentIntentResult(
                string.Empty,
                string.Empty,
                PaymentStatus.Failed,
                "An unexpected error occurred");
        }
    }

    public async Task<PaymentConfirmationResult> ConfirmPaymentAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Confirming Stripe payment intent: {PaymentIntentId}", paymentIntentId);

            var service = new PaymentIntentService();
            var paymentIntent = await _retryPolicy.ExecuteAsync(async () =>
                await service.GetAsync(paymentIntentId, cancellationToken: cancellationToken));

            if (paymentIntent.Status == "succeeded")
            {
                var charge = paymentIntent.Charges?.Data?.FirstOrDefault();
                var paymentMethodDetails = charge?.PaymentMethodDetails;

                return new PaymentConfirmationResult(
                    IsSuccessful: true,
                    Status: PaymentStatus.Succeeded,
                    ChargeId: charge?.Id,
                    CardLast4: paymentMethodDetails?.Card?.Last4,
                    CardBrand: paymentMethodDetails?.Card?.Brand,
                    ReceiptUrl: charge?.ReceiptUrl);
            }
            else if (paymentIntent.Status == "processing")
            {
                return new PaymentConfirmationResult(
                    IsSuccessful: false,
                    Status: PaymentStatus.Processing,
                    ErrorMessage: "Payment is still processing");
            }
            else if (paymentIntent.Status == "requires_action")
            {
                return new PaymentConfirmationResult(
                    IsSuccessful: false,
                    Status: PaymentStatus.RequiresAction,
                    ErrorMessage: "Payment requires additional action (e.g., 3D Secure)");
            }
            else
            {
                return new PaymentConfirmationResult(
                    IsSuccessful: false,
                    Status: PaymentStatusExtensions.FromStripeStatus(paymentIntent.Status),
                    ErrorMessage: paymentIntent.LastPaymentError?.Message ?? "Payment confirmation failed");
            }
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe error confirming payment: {Error}", ex.Message);
            return new PaymentConfirmationResult(
                IsSuccessful: false,
                Status: PaymentStatus.Failed,
                ErrorMessage: $"Stripe error: {ex.StripeError?.Message ?? ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error confirming payment");
            return new PaymentConfirmationResult(
                IsSuccessful: false,
                Status: PaymentStatus.Failed,
                ErrorMessage: "An unexpected error occurred");
        }
    }

    public async Task<bool> CancelPaymentIntentAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Cancelling Stripe payment intent: {PaymentIntentId}", paymentIntentId);

            var service = new PaymentIntentService();
            await _retryPolicy.ExecuteAsync(async () =>
                await service.CancelAsync(paymentIntentId, cancellationToken: cancellationToken));

            _logger.LogInformation("Payment intent cancelled successfully: {PaymentIntentId}", paymentIntentId);
            return true;
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe error cancelling payment intent: {Error}", ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error cancelling payment intent");
            return false;
        }
    }

    public async Task<RefundResult> CreateRefundAsync(
        string chargeId,
        Money amount,
        RefundReason reason,
        string? notes = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Creating Stripe refund for charge {ChargeId}, amount: {Amount}",
                chargeId,
                amount);

            var options = new RefundCreateOptions
            {
                Charge = chargeId,
                Amount = amount.ToSmallestUnit(),
                Reason = reason.ToStripeReason(),
                Metadata = new Dictionary<string, string>()
            };

            if (!string.IsNullOrWhiteSpace(notes))
            {
                options.Metadata["notes"] = notes;
            }

            var service = new RefundService();
            var refund = await _retryPolicy.ExecuteAsync(async () =>
                await service.CreateAsync(options, cancellationToken: cancellationToken));

            _logger.LogInformation(
                "Stripe refund created: {RefundId}, status: {Status}",
                refund.Id,
                refund.Status);

            var refundStatus = refund.Status switch
            {
                "succeeded" => RefundStatus.Succeeded,
                "pending" => RefundStatus.Pending,
                "failed" => RefundStatus.Failed,
                "canceled" => RefundStatus.Cancelled,
                _ => RefundStatus.Failed
            };

            return new RefundResult(
                refund.Id,
                refundStatus,
                refund.FailureReason);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe error creating refund: {Error}", ex.Message);
            return new RefundResult(
                string.Empty,
                RefundStatus.Failed,
                $"Stripe error: {ex.StripeError?.Message ?? ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating refund");
            return new RefundResult(
                string.Empty,
                RefundStatus.Failed,
                "An unexpected error occurred");
        }
    }

    public async Task<PaymentIntentStatusResult> GetPaymentIntentStatusAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var service = new PaymentIntentService();
            var paymentIntent = await service.GetAsync(paymentIntentId, cancellationToken: cancellationToken);

            var charge = paymentIntent.Charges?.Data?.FirstOrDefault();

            return new PaymentIntentStatusResult(
                Status: PaymentStatusExtensions.FromStripeStatus(paymentIntent.Status),
                ChargeId: charge?.Id,
                ErrorMessage: paymentIntent.LastPaymentError?.Message);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe error getting payment intent status: {Error}", ex.Message);
            return new PaymentIntentStatusResult(
                Status: PaymentStatus.Failed,
                ErrorMessage: $"Stripe error: {ex.StripeError?.Message ?? ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting payment intent status");
            return new PaymentIntentStatusResult(
                Status: PaymentStatus.Failed,
                ErrorMessage: "An unexpected error occurred");
        }
    }

    /// <summary>
    /// Determine if a Stripe exception is transient and should be retried
    /// </summary>
    private static bool IsTransientError(StripeException ex)
    {
        // Retry on network errors, rate limits, and server errors
        return ex.StripeError?.Type == "api_connection_error"
            || ex.StripeError?.Type == "rate_limit_error"
            || ex.HttpStatusCode >= 500;
    }
}
