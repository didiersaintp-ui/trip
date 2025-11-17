using BuildingBlocks.Common.Entities;
using BuildingBlocks.Common.Guards;

namespace PaymentService.Domain.ValueObjects;

/// <summary>
/// Value object representing monetary amount with currency
/// Ensures type safety and prevents mixing different currencies
/// </summary>
public sealed class Money : ValueObject
{
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Create(decimal amount, string currency)
    {
        Guard.Against.NegativeOrZero(amount, nameof(amount));
        Guard.Against.NullOrEmpty(currency, nameof(currency));
        Guard.Against.InvalidInput(currency, nameof(currency), c => c.Length == 3,
            "Currency code must be 3 characters (ISO 4217)");

        return new Money(amount, currency.ToUpperInvariant());
    }

    public static Money Zero(string currency) => new Money(0, currency.ToUpperInvariant());

    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot add money with different currencies: {Currency} and {other.Currency}");

        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot subtract money with different currencies: {Currency} and {other.Currency}");

        return new Money(Amount - other.Amount, Currency);
    }

    public Money Multiply(decimal factor)
    {
        return new Money(Amount * factor, Currency);
    }

    public bool IsGreaterThan(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot compare money with different currencies: {Currency} and {other.Currency}");

        return Amount > other.Amount;
    }

    public bool IsLessThan(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot compare money with different currencies: {Currency} and {other.Currency}");

        return Amount < other.Amount;
    }

    public bool IsZero() => Amount == 0;

    /// <summary>
    /// Convert to smallest currency unit (cents for USD, EUR, etc.)
    /// Required for Stripe API which uses cents
    /// </summary>
    public long ToSmallestUnit()
    {
        // Most currencies have 2 decimal places
        return (long)(Amount * 100);
    }

    /// <summary>
    /// Create from smallest currency unit (cents)
    /// </summary>
    public static Money FromSmallestUnit(long amountInCents, string currency)
    {
        decimal amount = amountInCents / 100.0m;
        return new Money(amount, currency.ToUpperInvariant());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Amount:F2} {Currency}";
}
