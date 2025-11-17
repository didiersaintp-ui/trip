using MediatR;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Commands;
using NotificationService.Application.Queries;

namespace NotificationService.API.Controllers;

/// <summary>
/// Contrôleur pour la gestion des devices
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class DevicesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<DevicesController> _logger;

    public DevicesController(IMediator mediator, ILogger<DevicesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Enregistre un nouveau device ou met à jour un device existant
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterDeviceResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceCommand command)
    {
        _logger.LogInformation("Registering device for user {UserId} on platform {Platform}",
            command.UserId, command.Platform);

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Désenregistre un device
    /// </summary>
    [HttpDelete("{deviceId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnregisterDevice(Guid deviceId)
    {
        var command = new UnregisterDeviceCommand
        {
            DeviceId = deviceId
        };

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return NotFound(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Met à jour les préférences de notifications d'un device
    /// </summary>
    [HttpPut("{deviceId}/preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDevicePreferences(Guid deviceId, [FromBody] UpdateDevicePreferencesCommand command)
    {
        command.DeviceId = deviceId;

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return NotFound(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Récupère les devices d'un utilisateur
    /// </summary>
    [HttpGet("user/{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserDevices(Guid userId)
    {
        var query = new GetUserDevicesQuery
        {
            UserId = userId
        };

        var devices = await _mediator.Send(query);

        return Ok(devices);
    }
}
