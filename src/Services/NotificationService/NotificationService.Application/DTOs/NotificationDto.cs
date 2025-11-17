using NotificationService.Domain.ValueObjects;

namespace NotificationService.Application.DTOs;

/// <summary>
/// DTO pour une notification
/// </summary>
public class NotificationDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Dictionary<string, object>? Data { get; set; }
    public string? ImageUrl { get; set; }
    public string? ActionUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? ClickedAt { get; set; }
    public string Language { get; set; } = "fr";
    public bool IsSilent { get; set; }
    public string? CampaignId { get; set; }
    public List<string> Tags { get; set; } = new();
}
