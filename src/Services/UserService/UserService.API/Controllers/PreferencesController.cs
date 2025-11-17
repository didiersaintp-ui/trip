using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserService.Application.Commands;
using UserService.Application.DTOs;
using UserService.Application.Queries;

namespace UserService.API.Controllers;

[ApiController]
[Route("api/users/me")]
[Authorize]
public class PreferencesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PreferencesController> _logger;

    public PreferencesController(IMediator mediator, ILogger<PreferencesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("User ID not found in token");
        }

        return userId;
    }

    [HttpGet("preferences")]
    [ProducesResponseType(typeof(UserPreferencesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetUserPreferencesQuery(userId);
            var result = await _mediator.Send(query, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user preferences");
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpPut("preferences")]
    [ProducesResponseType(typeof(UserPreferencesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdatePreferences(
        [FromBody] UserPreferencesDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var command = new UpdatePreferencesCommand(
                userId,
                dto.PreferredTransportModes,
                dto.ExcludedTransportModes,
                dto.OptimizationCriteria,
                dto.MaxWalkingDistanceMeters,
                dto.WalkingSpeed,
                dto.AvoidTransfers,
                dto.MaxTransfers,
                dto.PreferDirectRoutes,
                dto.EnablePushNotifications,
                dto.EnableEmailNotifications,
                dto.EnableSmsNotifications,
                dto.NotifyDelays,
                dto.NotifyAlternativeRoutes,
                dto.PreferredLanguage,
                dto.PreferredCurrency);

            var result = await _mediator.Send(command, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user preferences");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("favorite-addresses")]
    [ProducesResponseType(typeof(List<FavoriteAddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetFavoriteAddresses(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            // TODO: Implement GetFavoriteAddressesQuery
            return Ok(new List<FavoriteAddressDto>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting favorite addresses");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("favorite-addresses")]
    [ProducesResponseType(typeof(List<FavoriteAddressDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateFavoriteAddresses(
        [FromBody] List<FavoriteAddressDto> dtos,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            // TODO: Implement UpdateFavoriteAddressesCommand
            return Ok(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating favorite addresses");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("accessibility-preferences")]
    [ProducesResponseType(typeof(AccessibilityPreferencesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAccessibilityPreferences(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            // TODO: Implement GetAccessibilityPreferencesQuery
            return Ok(new AccessibilityPreferencesDto(
                false, false, false, false, false, false, false, null, false, null, false, false));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting accessibility preferences");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("accessibility-preferences")]
    [ProducesResponseType(typeof(AccessibilityPreferencesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateAccessibilityPreferences(
        [FromBody] AccessibilityPreferencesDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            // TODO: Implement UpdateAccessibilityPreferencesCommand
            return Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating accessibility preferences");
            return BadRequest(new { error = ex.Message });
        }
    }
}
