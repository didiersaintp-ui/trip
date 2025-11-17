using PaymentService.Domain.Entities;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Services;

/// <summary>
/// Service interface for payment processing (Stripe integration)
/// </summary>
public interface IPaymentProcessorService
{
    /// <summary>
    /// Create a payment intent with the payment provider (Stripe)
    /// </summary>
    Task<PaymentIntentResult> CreatePaymentIntentAsync(
        Money amount,
        PaymentMethod paymentMethod,
        Guid bookingId,
        Guid userId,
        string idempotencyKey,
        Dictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirm a payment intent
    /// </summary>
    Task<PaymentConfirmationResult> ConfirmPaymentAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancel a payment intent
    /// </summary>
    Task<bool> CancelPaymentIntentAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Create a refund for a payment
    /// </summary>
    Task<RefundResult> CreateRefundAsync(
        string chargeId,
        Money amount,
        RefundReason reason,
        string? notes = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get payment intent status from Stripe
    /// </summary>
    Task<PaymentIntentStatusResult> GetPaymentIntentStatusAsync(
        string paymentIntentId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of payment intent creation
/// </summary>
public record PaymentIntentResult(
    string PaymentIntentId,
    string ClientSecret,
    PaymentStatus Status,
    string? ErrorMessage = null);

/// <summary>
/// Result of payment confirmation
/// </summary>
public record PaymentConfirmationResult(
    bool IsSuccessful,
    PaymentStatus Status,
    string? ChargeId = null,
    string? CardLast4 = null,
    string? CardBrand = null,
    string? ReceiptUrl = null,
    string? ErrorMessage = null);

/// <summary>
/// Result of refund creation
/// </summary>
public record RefundResult(
    string RefundId,
    RefundStatus Status,
    string? ErrorMessage = null);

/// <summary>
/// Result of payment intent status check
/// </summary>
public record PaymentIntentStatusResult(
    PaymentStatus Status,
    string? ChargeId = null,
    string? ErrorMessage = null);
