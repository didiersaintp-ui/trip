namespace PaymentService.Infrastructure.Security;

/// <summary>
/// PCI-DSS Compliance Guidelines for Payment Service
///
/// CRITICAL SECURITY REQUIREMENTS:
///
/// 1. NEVER STORE SENSITIVE CARD DATA
///    - NEVER store full card numbers (PAN)
///    - NEVER store CVV/CVC codes
///    - NEVER store PIN numbers
///    - Only store last 4 digits and card brand for display purposes
///
/// 2. USE STRIPE FOR CARD DATA HANDLING
///    - All card data must be collected directly by Stripe (client-side)
///    - Use Stripe Elements or Stripe.js for card input
///    - Payment tokens (payment_method) are used instead of raw card data
///    - Our backend NEVER sees or handles raw card numbers
///
/// 3. SECURE API KEYS
///    - Store Stripe API keys in secure vault (Azure Key Vault, AWS Secrets Manager)
///    - NEVER commit API keys to source control
///    - Use different keys for development/production
///    - Rotate keys periodically
///
/// 4. VALIDATE WEBHOOK SIGNATURES
///    - Always validate Stripe webhook signatures
///    - Use webhook signing secrets from secure vault
///    - Reject webhooks with invalid signatures
///
/// 5. LOGGING SECURITY
///    - NEVER log full card numbers
///    - NEVER log CVV codes
///    - Mask sensitive data in logs (use last 4 digits only)
///    - Log payment IDs and references instead
///
/// 6. ENCRYPTION IN TRANSIT
///    - Use HTTPS/TLS for all API communications
///    - Enforce TLS 1.2 or higher
///    - Validate SSL certificates
///
/// 7. DATA RETENTION
///    - Only store payment metadata necessary for business operations
///    - Delete payment records according to retention policy
///    - Comply with GDPR/data privacy regulations
///
/// 8. ACCESS CONTROL
///    - Implement role-based access control (RBAC)
///    - Limit access to payment data
///    - Audit all access to payment information
///
/// 9. TESTING
///    - Use Stripe test mode for development
///    - Use test card numbers (4242 4242 4242 4242)
///    - NEVER use real cards in test environment
///
/// 10. MONITORING & ALERTING
///     - Monitor for unusual payment patterns
///     - Alert on payment failures and fraud attempts
///     - Track payment success/failure rates
///
/// SAQ A-EP COMPLIANCE:
/// By using Stripe Elements/Stripe.js and NOT directly handling card data,
/// we qualify for SAQ A-EP which has minimal PCI compliance requirements.
///
/// STRIPE HANDLES:
/// - Card data collection
/// - Card data storage
/// - Card data encryption
/// - PCI DSS Level 1 compliance
/// - 3D Secure authentication
/// - Fraud detection
///
/// WE HANDLE:
/// - Payment metadata
/// - Payment status tracking
/// - Refund processing
/// - Webhook validation
/// - Secure logging
/// </summary>
public static class PciDssCompliance
{
    /// <summary>
    /// Mask card number for logging (show last 4 digits only)
    /// </summary>
    public static string MaskCardNumber(string? cardNumber)
    {
        if (string.IsNullOrEmpty(cardNumber))
            return string.Empty;

        if (cardNumber.Length <= 4)
            return new string('*', cardNumber.Length);

        return $"****-****-****-{cardNumber[^4..]}";
    }

    /// <summary>
    /// Check if string contains potential card data (for validation)
    /// </summary>
    public static bool ContainsPotentialCardData(string input)
    {
        if (string.IsNullOrEmpty(input))
            return false;

        // Check for sequences of 13-19 digits (common card lengths)
        var digitSequence = new string(input.Where(char.IsDigit).ToArray());
        return digitSequence.Length >= 13 && digitSequence.Length <= 19;
    }

    /// <summary>
    /// Sanitize log message to remove potential card data
    /// </summary>
    public static string SanitizeForLogging(string message)
    {
        if (string.IsNullOrEmpty(message))
            return message;

        // Replace sequences of 13+ digits with masked version
        // This is a simple implementation - production should use more sophisticated patterns
        var words = message.Split(' ');
        for (int i = 0; i < words.Length; i++)
        {
            if (ContainsPotentialCardData(words[i]))
            {
                words[i] = "***REDACTED***";
            }
        }

        return string.Join(' ', words);
    }

    /// <summary>
    /// Test card numbers for development (Stripe test mode)
    /// </summary>
    public static class TestCards
    {
        public const string Visa = "4242424242424242";
        public const string VisaDebit = "4000056655665556";
        public const string Mastercard = "5555555555554444";
        public const string AmericanExpress = "378282246310005";
        public const string Declined = "4000000000000002";
        public const string InsufficientFunds = "4000000000009995";
        public const string Require3DSecure = "4000002500003155";
    }
}
