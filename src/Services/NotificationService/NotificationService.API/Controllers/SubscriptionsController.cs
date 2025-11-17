using MediatR;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Commands;
using NotificationService.Application.Queries;

namespace NotificationService.API.Controllers;

/// <summary>
/// Contrôleur pour la gestion des abonnements
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SubscriptionsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<SubscriptionsController> _logger;

    public SubscriptionsController(IMediator mediator, ILogger<SubscriptionsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Crée un abonnement à une ligne de transport
    /// </summary>
    [HttpPost("route/{routeId}")]
    [ProducesResponseType(typeof(CreateSubscriptionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubscribeToRoute(string routeId, [FromBody] SubscribeToRouteRequest request)
    {
        var command = new CreateSubscriptionCommand
        {
            UserId = request.UserId,
            Type = Domain.Entities.SubscriptionType.TransitLine,
            ResourceId = routeId,
            ResourceName = request.RouteName,
            Filters = request.Filters,
            ExpiresAt = request.ExpiresAt
        };

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Crée un abonnement personnalisé
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreateSubscriptionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateSubscription([FromBody] CreateSubscriptionCommand command)
    {
        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return BadRequest(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Supprime un abonnement
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSubscription(Guid id, [FromQuery] Guid userId)
    {
        var command = new DeleteSubscriptionCommand
        {
            SubscriptionId = id,
            UserId = userId
        };

        var result = await _mediator.Send(command);

        if (!result.IsSuccess)
        {
            return NotFound(new { error = result.ErrorMessage });
        }

        return Ok(result);
    }

    /// <summary>
    /// Récupère les abonnements d'un utilisateur
    /// </summary>
    [HttpGet("user/{userId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserSubscriptions(Guid userId, [FromQuery] bool activeOnly = true)
    {
        var query = new GetUserSubscriptionsQuery
        {
            UserId = userId,
            ActiveOnly = activeOnly
        };

        var subscriptions = await _mediator.Send(query);

        return Ok(subscriptions);
    }
}

public class SubscribeToRouteRequest
{
    public Guid UserId { get; set; }
    public string RouteName { get; set; } = string.Empty;
    public SubscriptionFiltersDto? Filters { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
