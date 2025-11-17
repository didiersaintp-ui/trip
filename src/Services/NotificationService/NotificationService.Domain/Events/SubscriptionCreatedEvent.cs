using NotificationService.Domain.Entities;

namespace NotificationService.Domain.Events;

/// <summary>
/// Événement levé lorsqu'un abonnement est créé
/// </summary>
public class SubscriptionCreatedEvent
{
    public Guid SubscriptionId { get; set; }
    public Guid UserId { get; set; }
    public SubscriptionType Type { get; set; }
    public string ResourceId { get; set; } = string.Empty;
    public string ResourceName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
