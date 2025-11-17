using BuildingBlocks.Common.Entities;
using BuildingBlocks.Common.Exceptions;
using PaymentService.Domain.Events;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Entities;

/// <summary>
/// Payment aggregate root - manages payment lifecycle
/// Encapsulates all payment-related business logic
/// </summary>
public class Payment : AggregateRoot
{
    private readonly List<Refund> _refunds = new();

    /// <summary>
    /// Payment Intent associated with this payment
    /// </summary>
    public PaymentIntent PaymentIntent { get; private set; } = null!;

    /// <summary>
    /// Payment Intent ID (navigation property)
    /// </summary>
    public Guid PaymentIntentId { get; private set; }

    /// <summary>
    /// Booking ID this payment is for
    /// </summary>
    public Guid BookingId { get; private set; }

    /// <summary>
    /// User ID who made the payment
    /// </summary>
    public Guid UserId { get; private set; }

    /// <summary>
    /// Total amount to be paid
    /// </summary>
    public Money TotalAmount { get; private set; } = null!;

    /// <summary>
    /// Amount already refunded
    /// </summary>
    public Money RefundedAmount { get; private set; } = null!;

    /// <summary>
    /// Net amount (total - refunded)
    /// </summary>
    public Money NetAmount => TotalAmount.Subtract(RefundedAmount);

    /// <summary>
    /// Payment method used
    /// </summary>
    public PaymentMethod PaymentMethod { get; private set; }

    /// <summary>
    /// Current payment status
    /// </summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>
    /// Stripe Charge ID (ch_xxx) - set after successful payment
    /// </summary>
    public string? StripeChargeId { get; private set; }

    /// <summary>
    /// Last 4 digits of card (for display purposes only)
    /// NEVER store full card number - PCI DSS compliance
    /// </summary>
    public string? CardLast4 { get; private set; }

    /// <summary>
    /// Card brand (Visa, Mastercard, etc.)
    /// </summary>
    public string? CardBrand { get; private set; }

    /// <summary>
    /// Receipt URL from Stripe
    /// </summary>
    public string? ReceiptUrl { get; private set; }

    /// <summary>
    /// Collection of refunds for this payment
    /// </summary>
    public IReadOnlyCollection<Refund> Refunds => _refunds.AsReadOnly();

    /// <summary>
    /// Idempotency key for preventing duplicate payments
    /// </summary>
    public string IdempotencyKey { get; private set; } = string.Empty;

    /// <summary>
    /// Additional metadata
    /// </summary>
    public Dictionary<string, string> Metadata { get; private set; } = new();

    /// <summary>
    /// Date when payment was completed
    /// </summary>
    public DateTime? CompletedAt { get; private set; }

    /// <summary>
    /// Date when payment failed
    /// </summary>
    public DateTime? FailedAt { get; private set; }

    /// <summary>
    /// Failure reason/error message
    /// </summary>
    public string? FailureReason { get; private set; }

    // EF Core constructor
    private Payment() { }

    private Payment(
        Guid id,
        PaymentIntent paymentIntent,
        Guid bookingId,
        Guid userId,
        Money totalAmount,
        PaymentMethod paymentMethod,
        string idempotencyKey)
    {
        Id = id;
        PaymentIntent = paymentIntent;
        PaymentIntentId = paymentIntent.Id;
        BookingId = bookingId;
        UserId = userId;
        TotalAmount = totalAmount;
        RefundedAmount = Money.Zero(totalAmount.Currency);
        PaymentMethod = paymentMethod;
        Status = PaymentStatus.Pending;
        IdempotencyKey = idempotencyKey;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public static Payment Create(
        PaymentIntent paymentIntent,
        Guid bookingId,
        Guid userId,
        Money totalAmount,
        PaymentMethod paymentMethod,
        string idempotencyKey,
        Dictionary<string, string>? metadata = null)
    {
        var payment = new Payment(
            Guid.NewGuid(),
            paymentIntent,
            bookingId,
            userId,
            totalAmount,
            paymentMethod,
            idempotencyKey);

        if (metadata != null)
        {
            payment.Metadata = metadata;
        }

        return payment;
    }

    /// <summary>
    /// Mark payment as completed - called when Stripe confirms successful payment
    /// </summary>
    public void MarkAsCompleted(
        string stripeChargeId,
        string? cardLast4 = null,
        string? cardBrand = null,
        string? receiptUrl = null)
    {
        if (Status == PaymentStatus.Succeeded)
            return; // Already completed (idempotent)

        if (Status.IsTerminal() && Status != PaymentStatus.Succeeded)
            throw new BusinessRuleException($"Cannot complete payment in {Status} status");

        Status = PaymentStatus.Succeeded;
        StripeChargeId = stripeChargeId;
        CardLast4 = cardLast4;
        CardBrand = cardBrand;
        ReceiptUrl = receiptUrl;
        CompletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        // Raise domain event
        AddDomainEvent(new PaymentCompletedEvent(
            Id,
            BookingId,
            UserId,
            TotalAmount,
            PaymentMethod,
            StripeChargeId));
    }

    /// <summary>
    /// Mark payment as failed
    /// </summary>
    public void MarkAsFailed(string failureReason)
    {
        if (Status == PaymentStatus.Failed)
            return; // Already failed (idempotent)

        Status = PaymentStatus.Failed;
        FailureReason = failureReason;
        FailedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        // Raise domain event
        AddDomainEvent(new PaymentFailedEvent(
            Id,
            BookingId,
            UserId,
            TotalAmount,
            failureReason));
    }

    /// <summary>
    /// Update payment status from Stripe webhook
    /// </summary>
    public void UpdateStatus(PaymentStatus newStatus, string? errorMessage = null)
    {
        Status = newStatus;
        UpdatedAt = DateTime.UtcNow;

        if (newStatus == PaymentStatus.Failed)
        {
            FailureReason = errorMessage;
            FailedAt = DateTime.UtcNow;
            AddDomainEvent(new PaymentFailedEvent(Id, BookingId, UserId, TotalAmount, errorMessage ?? "Unknown error"));
        }
    }

    /// <summary>
    /// Process refund for this payment
    /// </summary>
    public Refund ProcessRefund(
        Money refundAmount,
        RefundReason reason,
        Guid initiatedBy,
        string stripeRefundId,
        string? notes = null)
    {
        // Validate payment can be refunded
        if (!Status.CanBeRefunded())
            throw new BusinessRuleException($"Cannot refund payment in {Status} status");

        // Check if refund amount is valid
        var totalRefundable = TotalAmount.Subtract(RefundedAmount);
        if (refundAmount.IsGreaterThan(totalRefundable))
            throw new BusinessRuleException($"Refund amount {refundAmount} exceeds refundable amount {totalRefundable}");

        // Create refund
        var refund = Refund.Create(
            stripeRefundId,
            Id,
            refundAmount,
            reason,
            initiatedBy,
            notes);

        _refunds.Add(refund);

        // Update refunded amount
        RefundedAmount = RefundedAmount.Add(refundAmount);

        // Update payment status
        if (RefundedAmount.Amount == TotalAmount.Amount)
        {
            Status = PaymentStatus.Refunded;
        }
        else
        {
            Status = PaymentStatus.PartiallyRefunded;
        }

        UpdatedAt = DateTime.UtcNow;

        // Raise domain event
        AddDomainEvent(new RefundProcessedEvent(
            Id,
            refund.Id,
            BookingId,
            refundAmount,
            reason));

        return refund;
    }

    /// <summary>
    /// Cancel payment (only if not yet completed)
    /// </summary>
    public void Cancel()
    {
        if (!Status.CanBeCancelled())
            throw new BusinessRuleException($"Cannot cancel payment in {Status} status");

        Status = PaymentStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Update card details (last4 and brand) - called after payment
    /// </summary>
    public void UpdateCardDetails(string last4, string brand)
    {
        CardLast4 = last4;
        CardBrand = brand;
        UpdatedAt = DateTime.UtcNow;
    }
}
