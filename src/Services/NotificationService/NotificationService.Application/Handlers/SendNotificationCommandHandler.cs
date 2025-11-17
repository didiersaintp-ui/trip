using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.Services;
using NotificationService.Domain.ValueObjects;
using System.Text.Json;

namespace NotificationService.Application.Handlers;

/// <summary>
/// Handler pour envoyer une notification
/// </summary>
public class SendNotificationCommandHandler : IRequestHandler<SendNotificationCommand, SendNotificationResult>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IDeviceRepository _deviceRepository;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly ILogger<SendNotificationCommandHandler> _logger;

    public SendNotificationCommandHandler(
        INotificationRepository notificationRepository,
        IDeviceRepository deviceRepository,
        IPushNotificationService pushNotificationService,
        ILogger<SendNotificationCommandHandler> logger)
    {
        _notificationRepository = notificationRepository;
        _deviceRepository = deviceRepository;
        _pushNotificationService = pushNotificationService;
        _logger = logger;
    }

    public async Task<SendNotificationResult> Handle(SendNotificationCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Créer la notification
            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                DeviceId = request.DeviceId,
                Type = request.Type,
                Priority = request.Priority,
                Title = request.Title,
                Body = request.Body,
                Data = request.Data != null ? JsonSerializer.Serialize(request.Data) : null,
                ImageUrl = request.ImageUrl,
                ActionUrl = request.ActionUrl,
                Language = request.Language,
                IsSilent = request.IsSilent,
                BadgeCount = request.BadgeCount,
                Sound = request.Sound,
                CampaignId = request.CampaignId,
                Tags = request.Tags ?? new List<string>(),
                ExpiresAt = request.ExpiresAt,
                Status = NotificationStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                RetryCount = 0
            };

            await _notificationRepository.AddAsync(notification, cancellationToken);
            await _notificationRepository.SaveChangesAsync(cancellationToken);

            // Récupérer les devices de l'utilisateur
            List<Device> devices;
            if (request.DeviceId.HasValue)
            {
                var device = await _deviceRepository.GetByIdAsync(request.DeviceId.Value, cancellationToken);
                devices = device != null ? new List<Device> { device } : new List<Device>();
            }
            else
            {
                devices = await _deviceRepository.GetActiveByUserIdAsync(request.UserId, cancellationToken);
            }

            // Filtrer les devices selon les préférences
            devices = FilterDevicesByPreferences(devices, request.Type, request.Priority);

            if (!devices.Any())
            {
                _logger.LogWarning("No active devices found for user {UserId}", request.UserId);
                notification.Status = NotificationStatus.Failed;
                notification.ErrorMessage = "No active devices";
                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                await _notificationRepository.SaveChangesAsync(cancellationToken);

                return new SendNotificationResult
                {
                    NotificationId = notification.Id,
                    IsSuccess = false,
                    ErrorMessage = "No active devices found",
                    DevicesSent = 0
                };
            }

            // Envoyer aux devices
            var results = await _pushNotificationService.SendBatchAsync(devices, notification, cancellationToken);
            var successCount = results.Count(r => r.IsSuccess);

            // Mettre à jour le statut
            notification.Status = successCount > 0 ? NotificationStatus.Sent : NotificationStatus.Failed;
            notification.SentAt = DateTime.UtcNow;
            notification.ErrorMessage = successCount == 0 ? string.Join(", ", results.Select(r => r.ErrorMessage)) : null;

            await _notificationRepository.UpdateAsync(notification, cancellationToken);
            await _notificationRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Notification {NotificationId} sent to {DeviceCount} devices",
                notification.Id, successCount);

            return new SendNotificationResult
            {
                NotificationId = notification.Id,
                IsSuccess = successCount > 0,
                ErrorMessage = successCount == 0 ? "Failed to send to all devices" : null,
                DevicesSent = successCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending notification to user {UserId}", request.UserId);
            return new SendNotificationResult
            {
                NotificationId = Guid.Empty,
                IsSuccess = false,
                ErrorMessage = ex.Message,
                DevicesSent = 0
            };
        }
    }

    private List<Device> FilterDevicesByPreferences(List<Device> devices, NotificationType type, Priority priority)
    {
        var now = DateTime.UtcNow;
        var filtered = new List<Device>();

        foreach (var device in devices)
        {
            var prefs = device.Preferences;

            // Vérifier les préférences par type
            var isTypeEnabled = type switch
            {
                NotificationType.Alert => prefs.EnableAlerts,
                NotificationType.Reminder => prefs.EnableReminders,
                NotificationType.Promotion => prefs.EnablePromotions,
                NotificationType.Update => prefs.EnableUpdates,
                NotificationType.Confirmation => prefs.EnableConfirmations,
                NotificationType.DelayAlert => prefs.EnableDelayAlerts,
                _ => true
            };

            if (!isTypeEnabled)
                continue;

            // Vérifier quiet hours
            if (prefs.QuietHoursStart.HasValue && prefs.QuietHoursEnd.HasValue)
            {
                var currentHour = now.Hour;
                var inQuietHours = IsInQuietHours(currentHour, prefs.QuietHoursStart.Value, prefs.QuietHoursEnd.Value);

                if (inQuietHours && !(priority == Priority.Urgent && prefs.AllowUrgentDuringQuietHours))
                    continue;
            }

            filtered.Add(device);
        }

        return filtered;
    }

    private bool IsInQuietHours(int currentHour, int quietStart, int quietEnd)
    {
        if (quietStart < quietEnd)
        {
            return currentHour >= quietStart && currentHour < quietEnd;
        }
        else
        {
            // Quiet hours cross midnight
            return currentHour >= quietStart || currentHour < quietEnd;
        }
    }
}
