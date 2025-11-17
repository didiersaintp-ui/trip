using MediatR;
using NotificationService.Domain.Entities;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour créer un abonnement
/// </summary>
public class CreateSubscriptionCommand : IRequest<CreateSubscriptionResult>
{
    public Guid UserId { get; set; }
    public SubscriptionType Type { get; set; }
    public string ResourceId { get; set; } = string.Empty;
    public string ResourceName { get; set; } = string.Empty;
    public SubscriptionFiltersDto? Filters { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class SubscriptionFiltersDto
{
    public bool ReceiveDisruptionAlerts { get; set; } = true;
    public bool ReceiveDelayAlerts { get; set; } = true;
    public int MinDelayThresholdMinutes { get; set; } = 5;
    public bool ReceiveScheduleChanges { get; set; } = true;
    public bool ReceivePlannedWorks { get; set; } = false;
    public List<int> ActiveDaysOfWeek { get; set; } = new();
    public int? ActiveHoursStart { get; set; }
    public int? ActiveHoursEnd { get; set; }
}

public class CreateSubscriptionResult
{
    public Guid SubscriptionId { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}
