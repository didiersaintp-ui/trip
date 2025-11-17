namespace NotificationService.Application.DTOs;

/// <summary>
/// DTO pour un abonnement
/// </summary>
public class SubscriptionDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public string ResourceName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public SubscriptionFiltersDto Filters { get; set; } = new();
}

public class SubscriptionFiltersDto
{
    public bool ReceiveDisruptionAlerts { get; set; }
    public bool ReceiveDelayAlerts { get; set; }
    public int MinDelayThresholdMinutes { get; set; }
    public bool ReceiveScheduleChanges { get; set; }
    public bool ReceivePlannedWorks { get; set; }
    public List<int> ActiveDaysOfWeek { get; set; } = new();
    public int? ActiveHoursStart { get; set; }
    public int? ActiveHoursEnd { get; set; }
}
