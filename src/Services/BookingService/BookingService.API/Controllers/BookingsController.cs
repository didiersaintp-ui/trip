using BookingService.Application.Commands;
using BookingService.Application.DTOs;
using BookingService.Application.Queries;
using BookingService.Domain.Repositories;
using BookingService.Domain.Services;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ITicketGeneratorService _ticketGenerator;
    private readonly IBookingRepository _bookingRepository;
    private readonly ILogger<BookingsController> _logger;

    public BookingsController(
        IMediator mediator,
        ITicketGeneratorService ticketGenerator,
        IBookingRepository bookingRepository,
        ILogger<BookingsController> logger)
    {
        _mediator = mediator;
        _ticketGenerator = ticketGenerator;
        _bookingRepository = bookingRepository;
        _logger = logger;
    }

    /// <summary>
    /// Create a new booking
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BookingDto>> CreateBooking([FromBody] CreateBookingDto request)
    {
        try
        {
            var command = new CreateBookingCommand
            {
                UserId = request.UserId,
                RouteId = request.RouteId,
                DepartureTime = request.DepartureTime,
                ArrivalTime = request.ArrivalTime,
                Origin = request.Origin,
                Destination = request.Destination,
                TotalPrice = request.TotalPrice,
                Currency = request.Currency,
                RouteDetailsJson = request.RouteDetailsJson,
                Passengers = request.Passengers
            };

            var result = await _mediator.Send(command);

            _logger.LogInformation(
                "Booking created: {BookingReference} for user {UserId}",
                result.BookingReference,
                result.UserId);

            return CreatedAtAction(
                nameof(GetBookingById),
                new { id = result.Id },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create booking");
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get all bookings (optionally filtered by user)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<BookingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<BookingDto>>> GetBookings([FromQuery] Guid? userId = null)
    {
        var query = new GetBookingsQuery(userId);
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Get a booking by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> GetBookingById(Guid id)
    {
        var query = new GetBookingByIdQuery(id);
        var result = await _mediator.Send(query);

        if (result == null)
        {
            _logger.LogWarning("Booking {BookingId} not found", id);
            return NotFound();
        }

        return Ok(result);
    }

    /// <summary>
    /// Cancel a booking
    /// </summary>
    [HttpPut("{id}/cancel")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BookingDto>> CancelBooking(
        Guid id,
        [FromBody] CancelBookingRequest request)
    {
        try
        {
            var command = new CancelBookingCommand(id, request.Reason);
            var result = await _mediator.Send(command);

            _logger.LogInformation(
                "Booking {BookingReference} cancelled. Refund: {RefundAmount}",
                result.BookingReference,
                result.RefundAmount);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot cancel booking {BookingId}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel booking {BookingId}", id);
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Get digital ticket for a booking
    /// </summary>
    [HttpGet("{id}/ticket")]
    [ProducesResponseType(typeof(TicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDto>> GetTicket(
        Guid id,
        [FromQuery] Guid? passengerId = null)
    {
        var query = new GetTicketQuery(id, passengerId);
        var result = await _mediator.Send(query);

        if (result == null)
        {
            _logger.LogWarning("Ticket not found for booking {BookingId}", id);
            return NotFound();
        }

        return Ok(result);
    }

    /// <summary>
    /// Download ticket as PDF
    /// </summary>
    [HttpGet("{id}/ticket/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadTicketPdf(
        Guid id,
        [FromQuery] Guid? passengerId = null)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking == null) return NotFound();

        var ticket = passengerId.HasValue
            ? booking.Tickets.FirstOrDefault(t => t.PassengerId == passengerId.Value)
            : booking.Tickets.FirstOrDefault();

        if (ticket == null) return NotFound();

        var passenger = booking.Passengers.First(p => p.Id == ticket.PassengerId);

        var pdfBytes = await _ticketGenerator.GeneratePdfTicketAsync(ticket, booking, passenger);

        return File(
            pdfBytes,
            "application/pdf",
            $"ticket-{ticket.TicketNumber}.pdf");
    }

    /// <summary>
    /// Get Apple Wallet pass
    /// </summary>
    [HttpGet("{id}/tickets/{ticketId}/apple-wallet")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAppleWalletPass(Guid id, Guid ticketId)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking == null) return NotFound();

        var ticket = booking.Tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket == null) return NotFound();

        var passenger = booking.Passengers.First(p => p.Id == ticket.PassengerId);

        var passBytes = await _ticketGenerator.GenerateAppleWalletPassAsync(ticket, booking, passenger);

        return File(
            passBytes,
            "application/vnd.apple.pkpass",
            $"boarding-pass-{ticket.TicketNumber}.pkpass");
    }

    /// <summary>
    /// Get Google Wallet pass URL
    /// </summary>
    [HttpGet("{id}/tickets/{ticketId}/google-wallet")]
    [ProducesResponseType(typeof(GoogleWalletResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GoogleWalletResponse>> GetGoogleWalletPass(Guid id, Guid ticketId)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking == null) return NotFound();

        var ticket = booking.Tickets.FirstOrDefault(t => t.Id == ticketId);
        if (ticket == null) return NotFound();

        var passenger = booking.Passengers.First(p => p.Id == ticket.PassengerId);

        var passUrl = await _ticketGenerator.GenerateGoogleWalletPassUrlAsync(ticket, booking, passenger);

        return Ok(new GoogleWalletResponse { SaveUrl = passUrl });
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("/health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", service = "BookingService" });
    }
}

public class CancelBookingRequest
{
    public string Reason { get; set; } = string.Empty;
}

public class GoogleWalletResponse
{
    public string SaveUrl { get; set; } = string.Empty;
}
