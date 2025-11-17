namespace PaymentService.Domain.ValueObjects;

/// <summary>
/// Payment status enum following Stripe Payment Intent lifecycle
/// </summary>
public enum PaymentStatus
{
    /// <summary>
    /// Payment intent created, awaiting processing
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Payment is being processed (e.g., 3D Secure authentication)
    /// </summary>
    Processing = 1,

    /// <summary>
    /// Payment requires additional action (e.g., customer authentication)
    /// </summary>
    RequiresAction = 2,

    /// <summary>
    /// Payment requires payment method
    /// </summary>
    RequiresPaymentMethod = 3,

    /// <summary>
    /// Payment requires confirmation
    /// </summary>
    RequiresConfirmation = 4,

    /// <summary>
    /// Payment completed successfully
    /// </summary>
    Succeeded = 5,

    /// <summary>
    /// Payment failed (card declined, insufficient funds, etc.)
    /// </summary>
    Failed = 6,

    /// <summary>
    /// Payment cancelled by user or system
    /// </summary>
    Cancelled = 7,

    /// <summary>
    /// Payment refunded (partial or full)
    /// </summary>
    Refunded = 8,

    /// <summary>
    /// Payment partially refunded
    /// </summary>
    PartiallyRefunded = 9
}

/// <summary>
/// Extension methods for PaymentStatus
/// </summary>
public static class PaymentStatusExtensions
{
    public static bool IsTerminal(this PaymentStatus status)
    {
        return status is PaymentStatus.Succeeded
            or PaymentStatus.Failed
            or PaymentStatus.Cancelled
            or PaymentStatus.Refunded;
    }

    public static bool CanBeCancelled(this PaymentStatus status)
    {
        return status is PaymentStatus.Pending
            or PaymentStatus.RequiresAction
            or PaymentStatus.RequiresPaymentMethod
            or PaymentStatus.RequiresConfirmation;
    }

    public static bool CanBeRefunded(this PaymentStatus status)
    {
        return status is PaymentStatus.Succeeded
            or PaymentStatus.PartiallyRefunded;
    }

    public static string ToStripeStatus(this PaymentStatus status)
    {
        return status switch
        {
            PaymentStatus.Pending => "requires_payment_method",
            PaymentStatus.Processing => "processing",
            PaymentStatus.RequiresAction => "requires_action",
            PaymentStatus.RequiresPaymentMethod => "requires_payment_method",
            PaymentStatus.RequiresConfirmation => "requires_confirmation",
            PaymentStatus.Succeeded => "succeeded",
            PaymentStatus.Failed => "failed",
            PaymentStatus.Cancelled => "canceled",
            _ => "unknown"
        };
    }

    public static PaymentStatus FromStripeStatus(string stripeStatus)
    {
        return stripeStatus switch
        {
            "requires_payment_method" => PaymentStatus.RequiresPaymentMethod,
            "requires_confirmation" => PaymentStatus.RequiresConfirmation,
            "requires_action" => PaymentStatus.RequiresAction,
            "processing" => PaymentStatus.Processing,
            "succeeded" => PaymentStatus.Succeeded,
            "canceled" => PaymentStatus.Cancelled,
            _ => PaymentStatus.Failed
        };
    }
}
