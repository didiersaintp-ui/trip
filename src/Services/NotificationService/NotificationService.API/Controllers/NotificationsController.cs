using MediatR;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Commands;
using NotificationService.Application.Queries;

namespace NotificationService.API.Controllers;

/// <summary>
/// Contrôleur pour la gestion des notifications
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(IMediator mediator, ILogger<NotificationsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Envoie une notification à un utilisateur
    /// </summary>
    [HttpPost("send")]
    [ProducesResponseType(typeof(SendNotificationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendNotification([FromBody] SendNotificationCommand command)
    {
        _logger.LogInformation("Sending notification to user {UserId}", command.UserId);

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Envoie une notification en masse à plusieurs utilisateurs
    /// </summary>
    [HttpPost("send-bulk")]
    [ProducesResponseType(typeof(SendBulkNotificationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendBulkNotification([FromBody] SendBulkNotificationCommand command)
    {
        _logger.LogInformation("Sending bulk notification to {Count} users", command.UserIds.Count);

        var result = await _mediator.Send(command);

        return Ok(result);
    }

    /// <summary>
    /// Récupère une notification par son ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNotification(Guid id, [FromQuery] Guid userId)
    {
        var query = new GetNotificationQuery
        {
            NotificationId = id,
            UserId = userId
        };

        var notification = await _mediator.Send(query);

        if (notification == null)
        {
            return NotFound();
        }

        return Ok(notification);
    }

    /// <summary>
    /// Récupère les notifications d'un utilisateur
    /// </summary>
    [HttpGet("user/{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserNotifications(
        Guid userId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50)
    {
        var query = new GetUserNotificationsQuery
        {
            UserId = userId,
            Skip = skip,
            Take = Math.Min(take, 100) // Max 100
        };

        var notifications = await _mediator.Send(query);

        return Ok(notifications);
    }

    /// <summary>
    /// Marque une notification comme cliquée
    /// </summary>
    [HttpPost("{id}/clicked")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsClicked(Guid id, [FromBody] MarkNotificationClickedRequest request)
    {
        var command = new MarkNotificationClickedCommand
        {
            NotificationId = id,
            UserId = request.UserId
        };

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return NotFound(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Récupère les statistiques de notifications d'un utilisateur
    /// </summary>
    [HttpGet("user/{userId}/stats")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotificationStats(Guid userId)
    {
        var query = new GetNotificationStatsQuery
        {
            UserId = userId
        };

        var stats = await _mediator.Send(query);

        return Ok(stats);
    }
}

public class MarkNotificationClickedRequest
{
    public Guid UserId { get; set; }
}
