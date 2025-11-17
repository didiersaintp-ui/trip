using NotificationService.Domain.Entities;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Domain.Services;

/// <summary>
/// Service pour l'envoi de notifications push
/// </summary>
public interface IPushNotificationService
{
    /// <summary>
    /// Envoie une notification push à un device
    /// </summary>
    Task<PushNotificationResult> SendAsync(Device device, Notification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envoie une notification push à plusieurs devices
    /// </summary>
    Task<List<PushNotificationResult>> SendBatchAsync(List<Device> devices, Notification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valide un device token
    /// </summary>
    Task<bool> ValidateTokenAsync(string token, DevicePlatform platform, CancellationToken cancellationToken = default);
}

/// <summary>
/// Résultat d'envoi d'une notification push
/// </summary>
public class PushNotificationResult
{
    public bool IsSuccess { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime SentAt { get; set; }
    public Guid DeviceId { get; set; }
    public bool ShouldRetry { get; set; }
}
