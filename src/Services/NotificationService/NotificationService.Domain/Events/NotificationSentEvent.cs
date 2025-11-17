namespace NotificationService.Domain.Events;

/// <summary>
/// Événement levé lorsqu'une notification est envoyée
/// </summary>
public class NotificationSentEvent
{
    public Guid NotificationId { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}
