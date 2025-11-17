namespace PaymentService.Infrastructure.Stripe;

/// <summary>
/// Stripe configuration options
/// </summary>
public class StripeConfiguration
{
    public const string SectionName = "Stripe";

    /// <summary>
    /// Stripe Secret API Key (sk_test_... or sk_live_...)
    /// IMPORTANT: Should be stored in secure vault (Azure Key Vault, AWS Secrets Manager, etc.)
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Stripe Publishable Key (pk_test_... or pk_live_...)
    /// Can be exposed to client applications
    /// </summary>
    public string PublishableKey { get; set; } = string.Empty;

    /// <summary>
    /// Webhook signing secret for validating webhook signatures
    /// IMPORTANT: Should be stored in secure vault
    /// </summary>
    public string WebhookSecret { get; set; } = string.Empty;

    /// <summary>
    /// API version to use
    /// </summary>
    public string ApiVersion { get; set; } = "2023-10-16";

    /// <summary>
    /// Enable or disable Stripe payment processing
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Timeout for Stripe API calls in seconds
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Maximum retry attempts for failed API calls
    /// </summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Default currency for payments
    /// </summary>
    public string DefaultCurrency { get; set; } = "eur";

    /// <summary>
    /// Validate configuration
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(SecretKey))
            throw new InvalidOperationException("Stripe SecretKey is required");

        if (string.IsNullOrWhiteSpace(PublishableKey))
            throw new InvalidOperationException("Stripe PublishableKey is required");

        if (string.IsNullOrWhiteSpace(WebhookSecret))
            throw new InvalidOperationException("Stripe WebhookSecret is required");

        if (!SecretKey.StartsWith("sk_"))
            throw new InvalidOperationException("Invalid Stripe SecretKey format");

        if (!PublishableKey.StartsWith("pk_"))
            throw new InvalidOperationException("Invalid Stripe PublishableKey format");

        if (!WebhookSecret.StartsWith("whsec_"))
            throw new InvalidOperationException("Invalid Stripe WebhookSecret format");
    }
}
