using PaymentService.Domain.ValueObjects;

namespace PaymentService.Application.DTOs;

public record PaymentDto
{
    public Guid Id { get; init; }
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public decimal RefundedAmount { get; init; }
    public decimal NetAmount { get; init; }
    public string PaymentMethod { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? StripeChargeId { get; init; }
    public string? CardLast4 { get; init; }
    public string? CardBrand { get; init; }
    public string? ReceiptUrl { get; init; }
    public string IdempotencyKey { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public DateTime? FailedAt { get; init; }
    public string? FailureReason { get; init; }
    public List<RefundDto> Refunds { get; init; } = new();
}

public record PaymentIntentDto
{
    public Guid Id { get; init; }
    public string StripePaymentIntentId { get; init; } = string.Empty;
    public string ClientSecret { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string PaymentMethod { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record RefundDto
{
    public Guid Id { get; init; }
    public string StripeRefundId { get; init; } = string.Empty;
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public string Status { get; init; } = string.Empty;
    public Guid InitiatedBy { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ProcessedAt { get; init; }
}

public record CreatePaymentIntentRequest
{
    public Guid BookingId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "EUR";
    public string PaymentMethod { get; init; } = "Card";
    public Dictionary<string, string>? Metadata { get; init; }
}

public record ConfirmPaymentRequest
{
    public Guid PaymentId { get; init; }
    public string PaymentIntentId { get; init; } = string.Empty;
}

public record RefundPaymentRequest
{
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
    public string? Notes { get; init; }
}

public record CancelPaymentRequest
{
    public Guid PaymentId { get; init; }
}
