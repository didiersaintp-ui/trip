namespace PaymentService.Domain.ValueObjects;

/// <summary>
/// Supported payment methods
/// </summary>
public enum PaymentMethod
{
    /// <summary>
    /// Credit or debit card
    /// </summary>
    Card = 0,

    /// <summary>
    /// Apple Pay
    /// </summary>
    ApplePay = 1,

    /// <summary>
    /// Google Pay
    /// </summary>
    GooglePay = 2,

    /// <summary>
    /// SEPA Direct Debit
    /// </summary>
    Sepa = 3,

    /// <summary>
    /// PayPal
    /// </summary>
    Paypal = 4,

    /// <summary>
    /// Bancontact (Belgium)
    /// </summary>
    Bancontact = 5,

    /// <summary>
    /// iDEAL (Netherlands)
    /// </summary>
    Ideal = 6,

    /// <summary>
    /// Giropay (Germany)
    /// </summary>
    Giropay = 7
}

/// <summary>
/// Extension methods for PaymentMethod
/// </summary>
public static class PaymentMethodExtensions
{
    public static string ToStripePaymentMethodType(this PaymentMethod method)
    {
        return method switch
        {
            PaymentMethod.Card => "card",
            PaymentMethod.ApplePay => "card", // Apple Pay uses card payment method
            PaymentMethod.GooglePay => "card", // Google Pay uses card payment method
            PaymentMethod.Sepa => "sepa_debit",
            PaymentMethod.Paypal => "paypal",
            PaymentMethod.Bancontact => "bancontact",
            PaymentMethod.Ideal => "ideal",
            PaymentMethod.Giropay => "giropay",
            _ => "card"
        };
    }

    public static PaymentMethod FromStripePaymentMethodType(string stripeType)
    {
        return stripeType switch
        {
            "card" => PaymentMethod.Card,
            "sepa_debit" => PaymentMethod.Sepa,
            "paypal" => PaymentMethod.Paypal,
            "bancontact" => PaymentMethod.Bancontact,
            "ideal" => PaymentMethod.Ideal,
            "giropay" => PaymentMethod.Giropay,
            _ => PaymentMethod.Card
        };
    }

    public static bool RequiresRedirect(this PaymentMethod method)
    {
        return method is PaymentMethod.Ideal
            or PaymentMethod.Bancontact
            or PaymentMethod.Giropay;
    }

    public static bool SupportsInstantConfirmation(this PaymentMethod method)
    {
        return method is PaymentMethod.Card
            or PaymentMethod.ApplePay
            or PaymentMethod.GooglePay;
    }
}
