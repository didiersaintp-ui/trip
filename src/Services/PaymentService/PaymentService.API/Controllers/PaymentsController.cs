using MediatR;
using Microsoft.AspNetCore.Mvc;
using PaymentService.Application.Commands;
using PaymentService.Application.DTOs;
using PaymentService.Application.Queries;

namespace PaymentService.API.Controllers;

/// <summary>
/// Payments controller - manages payment operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IMediator mediator,
        ILogger<PaymentsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Create a payment intent
    /// </summary>
    /// <param name="request">Payment intent creation request</param>
    /// <returns>Payment intent with client secret</returns>
    [HttpPost("intents")]
    [ProducesResponseType(typeof(PaymentIntentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreatePaymentIntent([FromBody] CreatePaymentIntentRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Creating payment intent for booking {BookingId}, user {UserId}",
                request.BookingId,
                request.UserId);

            // Generate idempotency key from booking ID if not provided
            var idempotencyKey = $"booking_{request.BookingId}_{DateTime.UtcNow.Ticks}";

            var command = new CreatePaymentIntentCommand
            {
                BookingId = request.BookingId,
                UserId = request.UserId,
                Amount = request.Amount,
                Currency = request.Currency,
                PaymentMethod = request.PaymentMethod,
                IdempotencyKey = idempotencyKey,
                Metadata = request.Metadata
            };

            var result = await _mediator.Send(command);

            if (result.IsSuccess)
            {
                return Ok(result.Value);
            }

            return BadRequest(new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating payment intent");
            return StatusCode(500, new { error = "An error occurred while creating payment intent" });
        }
    }

    /// <summary>
    /// Confirm a payment
    /// </summary>
    /// <param name="request">Payment confirmation request</param>
    /// <returns>Confirmed payment details</returns>
    [HttpPost("confirm")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConfirmPayment([FromBody] ConfirmPaymentRequest request)
    {
        try
        {
            _logger.LogInformation("Confirming payment intent {PaymentIntentId}", request.PaymentIntentId);

            var command = new ConfirmPaymentCommand
            {
                PaymentIntentId = request.PaymentIntentId
            };

            var result = await _mediator.Send(command);

            if (result.IsSuccess)
            {
                return Ok(result.Value);
            }

            return BadRequest(new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming payment");
            return StatusCode(500, new { error = "An error occurred while confirming payment" });
        }
    }

    /// <summary>
    /// Refund a payment (total or partial)
    /// </summary>
    /// <param name="request">Refund request</param>
    /// <returns>Refund details</returns>
    [HttpPost("refund")]
    [ProducesResponseType(typeof(RefundDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RefundPayment([FromBody] RefundPaymentRequest request)
    {
        try
        {
            _logger.LogInformation(
                "Processing refund for payment {PaymentId}, amount {Amount}",
                request.PaymentId,
                request.Amount);

            // TODO: Get current user ID from authentication context
            var currentUserId = Guid.NewGuid(); // Replace with actual user from auth

            var command = new RefundPaymentCommand
            {
                PaymentId = request.PaymentId,
                Amount = request.Amount,
                Reason = request.Reason,
                InitiatedBy = currentUserId,
                Notes = request.Notes
            };

            var result = await _mediator.Send(command);

            if (result.IsSuccess)
            {
                return Ok(result.Value);
            }

            return BadRequest(new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing refund");
            return StatusCode(500, new { error = "An error occurred while processing refund" });
        }
    }

    /// <summary>
    /// Get payment by ID
    /// </summary>
    /// <param name="id">Payment ID</param>
    /// <returns>Payment details</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPayment(Guid id)
    {
        try
        {
            _logger.LogInformation("Getting payment {PaymentId}", id);

            var query = new GetPaymentByIdQuery(id);
            var result = await _mediator.Send(query);

            if (result.IsSuccess)
            {
                return Ok(result.Value);
            }

            return NotFound(new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment");
            return StatusCode(500, new { error = "An error occurred while retrieving payment" });
        }
    }

    /// <summary>
    /// Get payment by booking ID
    /// </summary>
    /// <param name="bookingId">Booking ID</param>
    /// <returns>Payment details</returns>
    [HttpGet("booking/{bookingId}")]
    [ProducesResponseType(typeof(PaymentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPaymentByBooking(Guid bookingId)
    {
        try
        {
            _logger.LogInformation("Getting payment for booking {BookingId}", bookingId);

            var query = new GetPaymentsByBookingIdQuery(bookingId);
            var result = await _mediator.Send(query);

            if (result.IsSuccess)
            {
                return Ok(result.Value);
            }

            return NotFound(new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment for booking");
            return StatusCode(500, new { error = "An error occurred while retrieving payment" });
        }
    }

    /// <summary>
    /// Cancel a payment
    /// </summary>
    /// <param name="id">Payment ID</param>
    /// <returns>Success status</returns>
    [HttpPost("{id}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelPayment(Guid id)
    {
        try
        {
            _logger.LogInformation("Cancelling payment {PaymentId}", id);

            var command = new CancelPaymentCommand { PaymentId = id };
            var result = await _mediator.Send(command);

            if (result.IsSuccess)
            {
                return Ok(new { message = "Payment cancelled successfully" });
            }

            return BadRequest(new { error = result.Error });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling payment");
            return StatusCode(500, new { error = "An error occurred while cancelling payment" });
        }
    }
}
