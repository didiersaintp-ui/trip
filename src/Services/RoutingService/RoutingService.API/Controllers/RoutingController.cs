using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoutingService.Application.Commands;
using RoutingService.Application.Queries;

namespace RoutingService.API.Controllers;

[ApiController]
[Route("api/routing")]
[Produces("application/json")]
public class RoutingController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<RoutingController> _logger;

    public RoutingController(
        IMediator mediator,
        ILogger<RoutingController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Planifie un trajet avec calcul d'itinéraires multimodaux
    /// </summary>
    /// <param name="command">Paramètres du trajet</param>
    /// <param name="cancellationToken">Token d'annulation</param>
    /// <returns>Liste d'itinéraires optimisés</returns>
    [HttpPost("plan")]
    [ProducesResponseType(typeof(PlanJourneyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PlanJourneyResponse>> PlanJourney(
        [FromBody] PlanJourneyCommand command,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Planning journey from ({FromLat},{FromLon}) to ({ToLat},{ToLon})",
                command.Origin.Latitude, command.Origin.Longitude,
                command.Destination.Latitude, command.Destination.Longitude);

            var result = await _mediator.Send(command, cancellationToken);

            _logger.LogInformation(
                "Returned {Count} itineraries for journey planning",
                result.Itineraries.Count);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error planning journey");
            return StatusCode(500, new { error = "An error occurred while planning the journey" });
        }
    }

    /// <summary>
    /// Récupère un itinéraire par son ID
    /// </summary>
    /// <param name="id">ID de l'itinéraire</param>
    /// <param name="cancellationToken">Token d'annulation</param>
    /// <returns>Détails de l'itinéraire</returns>
    [HttpGet("itineraries/{id}")]
    [ProducesResponseType(typeof(Application.DTOs.ItineraryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetItinerary(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Retrieving itinerary {Id}", id);

            var query = new GetItineraryQuery { ItineraryId = id };
            var result = await _mediator.Send(query, cancellationToken);

            if (result == null)
            {
                _logger.LogWarning("Itinerary {Id} not found", id);
                return NotFound(new { error = $"Itinerary {id} not found" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving itinerary {Id}", id);
            return StatusCode(500, new { error = "An error occurred while retrieving the itinerary" });
        }
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "healthy",
            service = "RoutingService",
            timestamp = DateTime.UtcNow
        });
    }
}
