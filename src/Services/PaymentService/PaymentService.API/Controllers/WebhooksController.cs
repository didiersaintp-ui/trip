using Microsoft.AspNetCore.Mvc;
using PaymentService.Infrastructure.Stripe;

namespace PaymentService.API.Controllers;

/// <summary>
/// Webhooks controller - handles Stripe webhook events
/// IMPORTANT: This endpoint must be publicly accessible and registered in Stripe dashboard
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class WebhooksController : ControllerBase
{
    private readonly StripeWebhookHandler _webhookHandler;
    private readonly ILogger<WebhooksController> _logger;

    public WebhooksController(
        StripeWebhookHandler webhookHandler,
        ILogger<WebhooksController> logger)
    {
        _webhookHandler = webhookHandler;
        _logger = logger;
    }

    /// <summary>
    /// Stripe webhook endpoint for payment events
    /// IMPORTANT: This endpoint validates webhook signatures to prevent spoofing
    /// Configure this URL in Stripe Dashboard: https://dashboard.stripe.com/webhooks
    /// </summary>
    /// <returns>200 OK if event processed successfully, 400 if signature invalid</returns>
    [HttpPost("stripe")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> StripeWebhook()
    {
        try
        {
            // Read the raw request body
            using var reader = new StreamReader(HttpContext.Request.Body);
            var json = await reader.ReadToEndAsync();

            // Get Stripe signature header
            var signatureHeader = Request.Headers["Stripe-Signature"].ToString();

            if (string.IsNullOrEmpty(signatureHeader))
            {
                _logger.LogWarning("Stripe webhook received without signature header");
                return BadRequest(new { error = "Missing Stripe signature" });
            }

            // Construct and validate event (this validates the signature)
            var stripeEvent = _webhookHandler.ConstructEvent(json, signatureHeader);

            if (stripeEvent == null)
            {
                _logger.LogWarning("Invalid Stripe webhook signature");
                return BadRequest(new { error = "Invalid signature" });
            }

            _logger.LogInformation(
                "Processing Stripe webhook: {EventType}, {EventId}",
                stripeEvent.Type,
                stripeEvent.Id);

            // Handle the event
            var success = await _webhookHandler.HandleEventAsync(stripeEvent);

            if (success)
            {
                _logger.LogInformation(
                    "Successfully processed Stripe webhook: {EventType}, {EventId}",
                    stripeEvent.Type,
                    stripeEvent.Id);
                return Ok(new { received = true });
            }

            _logger.LogWarning(
                "Failed to process Stripe webhook: {EventType}, {EventId}",
                stripeEvent.Type,
                stripeEvent.Id);
            return StatusCode(500, new { error = "Failed to process event" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Stripe webhook");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Health check endpoint for Stripe webhook
    /// </summary>
    [HttpGet("stripe/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult WebhookHealth()
    {
        return Ok(new
        {
            status = "healthy",
            service = "stripe-webhook",
            timestamp = DateTime.UtcNow
        });
    }
}
