using MediatR;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour envoyer une notification à un utilisateur
/// </summary>
public class SendNotificationCommand : IRequest<SendNotificationResult>
{
    public Guid UserId { get; set; }
    public Guid? DeviceId { get; set; }
    public NotificationType Type { get; set; }
    public Priority Priority { get; set; } = Priority.Normal;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Dictionary<string, object>? Data { get; set; }
    public string? ImageUrl { get; set; }
    public string? ActionUrl { get; set; }
    public string Language { get; set; } = "fr";
    public bool IsSilent { get; set; }
    public int? BadgeCount { get; set; }
    public string? Sound { get; set; }
    public string? CampaignId { get; set; }
    public List<string>? Tags { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class SendNotificationResult
{
    public Guid NotificationId { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
    public int DevicesSent { get; set; }
}
