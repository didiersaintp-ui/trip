using MediatR;
using Microsoft.AspNetCore.Mvc;
using RealtimeService.Application.DTOs;
using RealtimeService.Application.Queries;

namespace RealtimeService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RealtimeController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<RealtimeController> _logger;

    public RealtimeController(IMediator mediator, ILogger<RealtimeController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Get trip updates with optional filters
    /// </summary>
    /// <param name="tripId">Filter by trip ID</param>
    /// <param name="routeId">Filter by route ID</param>
    /// <param name="directionId">Filter by direction ID</param>
    /// <param name="onlyActive">Only include active trips (not canceled)</param>
    [HttpGet("trip-updates")]
    [ProducesResponseType(typeof(IEnumerable<TripUpdateDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<TripUpdateDto>>> GetTripUpdates(
        [FromQuery] string? tripId = null,
        [FromQuery] string? routeId = null,
        [FromQuery] int? directionId = null,
        [FromQuery] bool onlyActive = true)
    {
        _logger.LogInformation(
            "Getting trip updates. TripId: {TripId}, RouteId: {RouteId}, DirectionId: {DirectionId}",
            tripId, routeId, directionId);

        var query = new GetTripUpdatesQuery
        {
            TripId = tripId,
            RouteId = routeId,
            DirectionId = directionId,
            OnlyActive = onlyActive
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific trip update by trip ID
    /// </summary>
    [HttpGet("trip-updates/{tripId}")]
    [ProducesResponseType(typeof(TripUpdateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TripUpdateDto>> GetTripUpdate(string tripId)
    {
        _logger.LogInformation("Getting trip update for trip {TripId}", tripId);

        var query = new GetTripUpdateByIdQuery { TripId = tripId };
        var result = await _mediator.Send(query);

        if (result == null)
        {
            _logger.LogWarning("Trip update not found for trip {TripId}", tripId);
            return NotFound(new { message = $"Trip update not found for trip {tripId}" });
        }

        return Ok(result);
    }

    /// <summary>
    /// Get vehicle positions with optional filters
    /// </summary>
    /// <param name="vehicleId">Filter by vehicle ID</param>
    /// <param name="routeId">Filter by route ID</param>
    /// <param name="tripId">Filter by trip ID</param>
    /// <param name="minLat">Minimum latitude for bounding box</param>
    /// <param name="minLon">Minimum longitude for bounding box</param>
    /// <param name="maxLat">Maximum latitude for bounding box</param>
    /// <param name="maxLon">Maximum longitude for bounding box</param>
    [HttpGet("vehicle-positions")]
    [ProducesResponseType(typeof(IEnumerable<VehiclePositionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<VehiclePositionDto>>> GetVehiclePositions(
        [FromQuery] string? vehicleId = null,
        [FromQuery] string? routeId = null,
        [FromQuery] string? tripId = null,
        [FromQuery] double? minLat = null,
        [FromQuery] double? minLon = null,
        [FromQuery] double? maxLat = null,
        [FromQuery] double? maxLon = null)
    {
        _logger.LogInformation(
            "Getting vehicle positions. VehicleId: {VehicleId}, RouteId: {RouteId}, TripId: {TripId}",
            vehicleId, routeId, tripId);

        GeographicBounds? bounds = null;
        if (minLat.HasValue && minLon.HasValue && maxLat.HasValue && maxLon.HasValue)
        {
            bounds = new GeographicBounds
            {
                MinLatitude = minLat.Value,
                MinLongitude = minLon.Value,
                MaxLatitude = maxLat.Value,
                MaxLongitude = maxLon.Value
            };
        }

        var query = new GetVehiclePositionsQuery
        {
            VehicleId = vehicleId,
            RouteId = routeId,
            TripId = tripId,
            Bounds = bounds
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific vehicle position by vehicle ID
    /// </summary>
    [HttpGet("vehicle-positions/{vehicleId}")]
    [ProducesResponseType(typeof(VehiclePositionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VehiclePositionDto>> GetVehiclePosition(string vehicleId)
    {
        _logger.LogInformation("Getting vehicle position for vehicle {VehicleId}", vehicleId);

        var query = new GetVehiclePositionByIdQuery { VehicleId = vehicleId };
        var result = await _mediator.Send(query);

        if (result == null)
        {
            _logger.LogWarning("Vehicle position not found for vehicle {VehicleId}", vehicleId);
            return NotFound(new { message = $"Vehicle position not found for vehicle {vehicleId}" });
        }

        return Ok(result);
    }

    /// <summary>
    /// Get service alerts with optional filters
    /// </summary>
    /// <param name="alertId">Filter by alert ID</param>
    /// <param name="routeId">Filter by route ID</param>
    /// <param name="stopId">Filter by stop ID</param>
    /// <param name="tripId">Filter by trip ID</param>
    /// <param name="onlyActive">Only include currently active alerts</param>
    /// <param name="severity">Filter by severity level</param>
    [HttpGet("alerts")]
    [ProducesResponseType(typeof(IEnumerable<AlertDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<AlertDto>>> GetAlerts(
        [FromQuery] string? alertId = null,
        [FromQuery] string? routeId = null,
        [FromQuery] string? stopId = null,
        [FromQuery] string? tripId = null,
        [FromQuery] bool onlyActive = true,
        [FromQuery] string? severity = null)
    {
        _logger.LogInformation(
            "Getting alerts. RouteId: {RouteId}, StopId: {StopId}, Severity: {Severity}",
            routeId, stopId, severity);

        var query = new GetAlertsQuery
        {
            AlertId = alertId,
            RouteId = routeId,
            StopId = stopId,
            TripId = tripId,
            OnlyActive = onlyActive,
            Severity = severity
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific alert by alert ID
    /// </summary>
    [HttpGet("alerts/{alertId}")]
    [ProducesResponseType(typeof(AlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AlertDto>> GetAlert(string alertId)
    {
        _logger.LogInformation("Getting alert {AlertId}", alertId);

        var query = new GetAlertByIdQuery { AlertId = alertId };
        var result = await _mediator.Send(query);

        if (result == null)
        {
            _logger.LogWarning("Alert not found: {AlertId}", alertId);
            return NotFound(new { message = $"Alert not found: {alertId}" });
        }

        return Ok(result);
    }
}
