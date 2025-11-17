namespace NotificationService.Application.DTOs;

/// <summary>
/// DTO pour un device
/// </summary>
public class DeviceDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string? DeviceModel { get; set; }
    public string? OsVersion { get; set; }
    public string? AppVersion { get; set; }
    public string Language { get; set; } = "fr";
    public string? Timezone { get; set; }
    public bool IsActive { get; set; }
    public DateTime RegisteredAt { get; set; }
    public DateTime LastActiveAt { get; set; }
    public DevicePreferencesDto Preferences { get; set; } = new();
}

public class DevicePreferencesDto
{
    public bool EnableAlerts { get; set; }
    public bool EnableReminders { get; set; }
    public bool EnablePromotions { get; set; }
    public bool EnableUpdates { get; set; }
    public bool EnableConfirmations { get; set; }
    public bool EnableDelayAlerts { get; set; }
    public bool EnableEmailNotifications { get; set; }
    public int? QuietHoursStart { get; set; }
    public int? QuietHoursEnd { get; set; }
    public bool AllowUrgentDuringQuietHours { get; set; }
}
