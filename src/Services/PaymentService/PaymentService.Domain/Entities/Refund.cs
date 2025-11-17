using BuildingBlocks.Common.Entities;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Domain.Entities;

/// <summary>
/// Refund entity - represents a refund of a payment
/// Maps to Stripe Refund
/// </summary>
public class Refund : BaseEntity
{
    /// <summary>
    /// Stripe Refund ID (re_xxx)
    /// </summary>
    public string StripeRefundId { get; private set; } = string.Empty;

    /// <summary>
    /// Payment ID this refund is for
    /// </summary>
    public Guid PaymentId { get; private set; }

    /// <summary>
    /// Amount to be refunded
    /// </summary>
    public Money Amount { get; private set; } = null!;

    /// <summary>
    /// Reason for refund
    /// </summary>
    public RefundReason Reason { get; private set; }

    /// <summary>
    /// Additional notes/description for the refund
    /// </summary>
    public string? Notes { get; private set; }

    /// <summary>
    /// Refund status
    /// </summary>
    public RefundStatus Status { get; private set; }

    /// <summary>
    /// User who initiated the refund
    /// </summary>
    public Guid InitiatedBy { get; private set; }

    /// <summary>
    /// Date when refund was processed
    /// </summary>
    public DateTime? ProcessedAt { get; private set; }

    /// <summary>
    /// Error message if refund failed
    /// </summary>
    public string? ErrorMessage { get; private set; }

    // EF Core constructor
    private Refund() { }

    private Refund(
        Guid id,
        string stripeRefundId,
        Guid paymentId,
        Money amount,
        RefundReason reason,
        Guid initiatedBy,
        string? notes = null)
    {
        Id = id;
        StripeRefundId = stripeRefundId;
        PaymentId = paymentId;
        Amount = amount;
        Reason = reason;
        InitiatedBy = initiatedBy;
        Notes = notes;
        Status = RefundStatus.Pending;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public static Refund Create(
        string stripeRefundId,
        Guid paymentId,
        Money amount,
        RefundReason reason,
        Guid initiatedBy,
        string? notes = null)
    {
        return new Refund(
            Guid.NewGuid(),
            stripeRefundId,
            paymentId,
            amount,
            reason,
            initiatedBy,
            notes);
    }

    public void MarkAsSucceeded()
    {
        Status = RefundStatus.Succeeded;
        ProcessedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkAsFailed(string errorMessage)
    {
        Status = RefundStatus.Failed;
        ErrorMessage = errorMessage;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status != RefundStatus.Pending)
            throw new InvalidOperationException($"Cannot cancel refund in {Status} status");

        Status = RefundStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Refund status enum
/// </summary>
public enum RefundStatus
{
    Pending = 0,
    Processing = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4
}

/// <summary>
/// Refund reason enum - maps to Stripe refund reasons
/// </summary>
public enum RefundReason
{
    /// <summary>
    /// Duplicate transaction
    /// </summary>
    Duplicate = 0,

    /// <summary>
    /// Fraudulent transaction
    /// </summary>
    Fraudulent = 1,

    /// <summary>
    /// Customer requested refund
    /// </summary>
    RequestedByCustomer = 2,

    /// <summary>
    /// Service cancelled
    /// </summary>
    ServiceCancelled = 3,

    /// <summary>
    /// Service not provided
    /// </summary>
    ServiceNotProvided = 4,

    /// <summary>
    /// Other reason
    /// </summary>
    Other = 5
}

/// <summary>
/// Extension methods for RefundReason
/// </summary>
public static class RefundReasonExtensions
{
    public static string ToStripeReason(this RefundReason reason)
    {
        return reason switch
        {
            RefundReason.Duplicate => "duplicate",
            RefundReason.Fraudulent => "fraudulent",
            RefundReason.RequestedByCustomer => "requested_by_customer",
            _ => "requested_by_customer"
        };
    }
}
