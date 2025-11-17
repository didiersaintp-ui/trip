using MediatR;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour envoyer une notification en masse
/// </summary>
public class SendBulkNotificationCommand : IRequest<SendBulkNotificationResult>
{
    public List<Guid> UserIds { get; set; } = new();
    public NotificationType Type { get; set; }
    public Priority Priority { get; set; } = Priority.Normal;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Dictionary<string, object>? Data { get; set; }
    public string? ImageUrl { get; set; }
    public string? ActionUrl { get; set; }
    public string Language { get; set; } = "fr";
    public bool IsSilent { get; set; }
    public string? CampaignId { get; set; }
    public List<string>? Tags { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class SendBulkNotificationResult
{
    public int TotalUsers { get; set; }
    public int NotificationsCreated { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<string> Errors { get; set; } = new();
}
