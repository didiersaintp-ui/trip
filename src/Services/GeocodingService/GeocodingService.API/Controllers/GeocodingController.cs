using GeocodingService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace GeocodingService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GeocodingController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<GeocodingController> _logger;

    public GeocodingController(IMediator mediator, ILogger<GeocodingController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Recherche une adresse
    /// </summary>
    /// <param name="query">Requête de recherche</param>
    [HttpPost("search")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchAddress([FromBody] SearchAddressQuery query)
    {
        try
        {
            _logger.LogInformation("Searching address: {Query}", query.Query);
            var result = await _mediator.Send(query);
            return Ok(new { success = true, data = result, count = result.Count() });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching address: {Query}", query.Query);
            return BadRequest(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// Géocodage inverse : trouve l'adresse à partir de coordonnées
    /// </summary>
    /// <param name="query">Coordonnées</param>
    [HttpPost("reverse")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReverseGeocode([FromBody] ReverseGeocodeQuery query)
    {
        try
        {
            _logger.LogInformation("Reverse geocoding: {Lat}, {Lon}", query.Latitude, query.Longitude);
            var result = await _mediator.Send(query);

            if (result == null)
            {
                return NotFound(new { success = false, message = "No address found for these coordinates" });
            }

            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reverse geocoding: {Lat}, {Lon}", query.Latitude, query.Longitude);
            return BadRequest(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// Autocomplétion d'adresse pour la saisie utilisateur
    /// </summary>
    /// <param name="query">Requête d'autocomplétion</param>
    [HttpPost("autocomplete")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Autocomplete([FromBody] AutocompleteQuery query)
    {
        try
        {
            _logger.LogInformation("Autocomplete: {Query}", query.Query);
            var result = await _mediator.Send(query);
            return Ok(new { success = true, data = result, count = result.Count() });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error autocomplete: {Query}", query.Query);
            return BadRequest(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// Recherche de lieux d'intérêt (POI)
    /// </summary>
    /// <param name="query">Requête de recherche de lieux</param>
    [HttpPost("places/search")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchPlaces([FromBody] SearchPlacesQuery query)
    {
        try
        {
            _logger.LogInformation("Searching places: {Query}", query.Query);
            var result = await _mediator.Send(query);
            return Ok(new { success = true, data = result, count = result.Count() });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching places: {Query}", query.Query);
            return BadRequest(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// Recherche de lieux à proximité
    /// </summary>
    /// <param name="query">Requête de recherche à proximité</param>
    [HttpPost("places/nearby")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SearchNearbyPlaces([FromBody] SearchNearbyPlacesQuery query)
    {
        try
        {
            _logger.LogInformation("Searching nearby places: {Lat}, {Lon}, {Radius}m",
                query.Latitude, query.Longitude, query.RadiusMeters);
            var result = await _mediator.Send(query);
            return Ok(new { success = true, data = result, count = result.Count() });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching nearby places");
            return BadRequest(new { success = false, error = ex.Message });
        }
    }

    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new { status = "healthy", service = "GeocodingService", timestamp = DateTime.UtcNow });
    }
}
