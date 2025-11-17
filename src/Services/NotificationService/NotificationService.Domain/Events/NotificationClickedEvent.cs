namespace NotificationService.Domain.Events;

/// <summary>
/// Événement levé lorsqu'une notification est cliquée
/// </summary>
public class NotificationClickedEvent
{
    public Guid NotificationId { get; set; }
    public Guid UserId { get; set; }
    public Guid? DeviceId { get; set; }
    public DateTime ClickedAt { get; set; }
    public string? ActionUrl { get; set; }
}
