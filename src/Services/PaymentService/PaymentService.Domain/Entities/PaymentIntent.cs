using BuildingBlocks.Common.Entities;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Entities;

/// <summary>
/// Payment Intent entity - represents the intent to collect payment
/// Maps to Stripe Payment Intent
/// </summary>
public class PaymentIntent : BaseEntity
{
    /// <summary>
    /// Stripe Payment Intent ID (pi_xxx)
    /// </summary>
    public string StripePaymentIntentId { get; private set; } = string.Empty;

    /// <summary>
    /// Amount to be paid
    /// </summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>
    /// Payment method type
    /// </summary>
    public PaymentMethod PaymentMethod { get; private set; }

    /// <summary>
    /// Current status of the payment intent
    /// </summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>
    /// Client secret for completing payment on client side
    /// </summary>
    public string ClientSecret { get; private set; } = string.Empty;

    /// <summary>
    /// Booking ID this payment is for
    /// </summary>
    public Guid BookingId { get; private set; }

    /// <summary>
    /// User ID making the payment
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// Idempotency key for preventing duplicate payments
    /// </summary>
    public string IdempotencyKey { get; private set; } = string.Empty;

    /// <summary>
    /// Last payment error message if any
    /// </summary>
    public string? LastError { get; private set; }

    /// <summary>
    /// Metadata for additional information
    /// </summary>
    public Dictionary<string, string> Metadata { get; private set; } = new();

    /// <summary>
    /// Date when payment was confirmed
    /// </summary>
    public DateTime? ConfirmedAt { get; private set; }

    /// <summary>
    /// Date when payment was cancelled
    /// </summary>
    public DateTime? CancelledAt { get; private set; }

    // EF Core constructor
    private PaymentIntent() { }

    private PaymentIntent(
        Guid id,
        string stripePaymentIntentId,
        Money amount,
        PaymentMethod paymentMethod,
        string clientSecret,
        Guid bookingId,
        Guid userId,
        string idempotencyKey)
    {
        Id = id;
        StripePaymentIntentId = stripePaymentIntentId;
        Amount = amount;
        PaymentMethod = paymentMethod;
        ClientSecret = clientSecret;
        BookingId = bookingId;
        UserId = userId;
        IdempotencyKey = idempotencyKey;
        Status = PaymentStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public static PaymentIntent Create(
        string stripePaymentIntentId,
        Money amount,
        PaymentMethod paymentMethod,
        string clientSecret,
        Guid bookingId,
        Guid userId,
        string idempotencyKey,
        Dictionary<string, string>? metadata = null)
    {
        var intent = new PaymentIntent(
            Guid.NewGuid(),
            stripePaymentIntentId,
            amount,
            paymentMethod,
            clientSecret,
            bookingId,
            userId,
            idempotencyKey);

        if (metadata != null)
        {
            intent.Metadata = metadata;
        }

        return intent;
    }

    public void UpdateStatus(PaymentStatus newStatus, string? errorMessage = null)
    {
        Status = newStatus;
        LastError = errorMessage;
        UpdatedAt = DateTime.UtcNow;

        if (newStatus == PaymentStatus.Succeeded)
        {
            ConfirmedAt = DateTime.UtcNow;
        }
        else if (newStatus == PaymentStatus.Cancelled)
        {
            CancelledAt = DateTime.UtcNow;
        }
    }

    public void Confirm()
    {
        if (Status.IsTerminal())
            throw new InvalidOperationException($"Cannot confirm payment in {Status} status");

        Status = PaymentStatus.Succeeded;
        ConfirmedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (!Status.CanBeCancelled())
            throw new InvalidOperationException($"Cannot cancel payment in {Status} status");

        Status = PaymentStatus.Cancelled;
        CancelledAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Fail(string errorMessage)
    {
        Status = PaymentStatus.Failed;
        LastError = errorMessage;
        UpdatedAt = DateTime.UtcNow;
    }
}
