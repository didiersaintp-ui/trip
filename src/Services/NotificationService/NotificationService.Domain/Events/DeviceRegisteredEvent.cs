using NotificationService.Domain.ValueObjects;

namespace NotificationService.Domain.Events;

/// <summary>
/// Événement levé lorsqu'un device est enregistré
/// </summary>
public class DeviceRegisteredEvent
{
    public Guid DeviceId { get; set; }
    public Guid UserId { get; set; }
    public DevicePlatform Platform { get; set; }
    public DateTime RegisteredAt { get; set; }
}
