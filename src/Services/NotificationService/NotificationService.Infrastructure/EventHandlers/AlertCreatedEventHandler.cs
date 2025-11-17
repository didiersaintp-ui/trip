using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Infrastructure.EventHandlers;

/// <summary>
/// Event handler pour les alertes créées par le Realtime-Service
/// Souscrit aux événements d'alertes et crée des notifications pour les abonnés
/// </summary>
public class AlertCreatedEventHandler
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IMediator _mediator;
    private readonly ILogger<AlertCreatedEventHandler> _logger;

    public AlertCreatedEventHandler(
        ISubscriptionRepository subscriptionRepository,
        IMediator mediator,
        ILogger<AlertCreatedEventHandler> logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Traite un événement d'alerte reçu du Realtime-Service
    /// </summary>
    public async Task HandleAsync(AlertCreatedEvent alertEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing alert event for resource {ResourceId}", alertEvent.ResourceId);

            // Récupérer les utilisateurs abonnés à cette ressource
            var subscribedUserIds = await _subscriptionRepository.GetSubscribedUserIdsAsync(
                alertEvent.ResourceId, cancellationToken);

            if (!subscribedUserIds.Any())
            {
                _logger.LogInformation("No subscribers found for resource {ResourceId}", alertEvent.ResourceId);
                return;
            }

            // Créer des notifications pour chaque utilisateur abonné
            foreach (var userId in subscribedUserIds)
            {
                var command = new SendNotificationCommand
                {
                    UserId = userId,
                    Type = MapAlertTypeToNotificationType(alertEvent.AlertType),
                    Priority = MapSeverityToPriority(alertEvent.Severity),
                    Title = alertEvent.Title,
                    Body = alertEvent.Description,
                    ImageUrl = alertEvent.ImageUrl,
                    ActionUrl = $"maas://alerts/{alertEvent.AlertId}",
                    Language = "fr",
                    Tags = new List<string> { "alert", alertEvent.ResourceId, alertEvent.AlertType }
                };

                await _mediator.Send(command, cancellationToken);
            }

            _logger.LogInformation("Created notifications for {Count} subscribers", subscribedUserIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling alert event for resource {ResourceId}", alertEvent.ResourceId);
        }
    }

    private NotificationType MapAlertTypeToNotificationType(string alertType)
    {
        return alertType.ToLower() switch
        {
            "disruption" => NotificationType.Alert,
            "delay" => NotificationType.DelayAlert,
            "information" => NotificationType.Update,
            _ => NotificationType.Alert
        };
    }

    private Priority MapSeverityToPriority(string severity)
    {
        return severity.ToLower() switch
        {
            "critical" => Priority.Urgent,
            "high" => Priority.High,
            "medium" => Priority.Normal,
            "low" => Priority.Low,
            _ => Priority.Normal
        };
    }
}

/// <summary>
/// Événement d'alerte reçu du Realtime-Service
/// </summary>
public class AlertCreatedEvent
{
    public string AlertId { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public string AlertType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}
