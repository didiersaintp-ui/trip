using MediatR;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour mettre à jour les préférences d'un device
/// </summary>
public class UpdateDevicePreferencesCommand : IRequest<UpdateDevicePreferencesResult>
{
    public Guid DeviceId { get; set; }
    public bool? EnableAlerts { get; set; }
    public bool? EnableReminders { get; set; }
    public bool? EnablePromotions { get; set; }
    public bool? EnableUpdates { get; set; }
    public bool? EnableConfirmations { get; set; }
    public bool? EnableDelayAlerts { get; set; }
    public bool? EnableEmailNotifications { get; set; }
    public int? QuietHoursStart { get; set; }
    public int? QuietHoursEnd { get; set; }
    public bool? AllowUrgentDuringQuietHours { get; set; }
}

public class UpdateDevicePreferencesResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}
