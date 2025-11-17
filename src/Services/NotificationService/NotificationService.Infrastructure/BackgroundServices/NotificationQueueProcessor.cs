using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.Services;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Infrastructure.BackgroundServices;

/// <summary>
/// Background service pour traiter la queue de notifications
/// </summary>
public class NotificationQueueProcessor : BackgroundService
{
    private readonly ILogger<NotificationQueueProcessor> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _processingInterval = TimeSpan.FromSeconds(10);

    public NotificationQueueProcessor(
        ILogger<NotificationQueueProcessor> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Notification Queue Processor started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingNotificationsAsync(stoppingToken);
                await ProcessExpiredNotificationsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing notification queue");
            }

            await Task.Delay(_processingInterval, stoppingToken);
        }

        _logger.LogInformation("Notification Queue Processor stopped");
    }

    private async Task ProcessPendingNotificationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var notificationRepository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();
        var pushNotificationService = scope.ServiceProvider.GetRequiredService<IPushNotificationService>();

        var pendingNotifications = await notificationRepository.GetPendingNotificationsAsync(100, cancellationToken);

        _logger.LogDebug("Processing {Count} pending notifications", pendingNotifications.Count);

        foreach (var notification in pendingNotifications)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            try
            {
                // Récupérer les devices
                var devices = notification.DeviceId.HasValue
                    ? new[] { await deviceRepository.GetByIdAsync(notification.DeviceId.Value, cancellationToken) }
                        .Where(d => d != null).ToList()!
                    : await deviceRepository.GetActiveByUserIdAsync(notification.UserId, cancellationToken);

                if (!devices.Any())
                {
                    notification.Status = NotificationStatus.Failed;
                    notification.ErrorMessage = "No active devices found";
                    await notificationRepository.UpdateAsync(notification, cancellationToken);
                    await notificationRepository.SaveChangesAsync(cancellationToken);
                    continue;
                }

                // Envoyer aux devices
                var results = await pushNotificationService.SendBatchAsync(devices, notification, cancellationToken);
                var successCount = results.Count(r => r.IsSuccess);

                // Mettre à jour le statut
                notification.Status = successCount > 0 ? NotificationStatus.Sent : NotificationStatus.Failed;
                notification.SentAt = DateTime.UtcNow;
                notification.ErrorMessage = successCount == 0
                    ? string.Join(", ", results.Select(r => r.ErrorMessage).Where(e => e != null))
                    : null;

                // Retry si nécessaire
                if (successCount == 0 && results.Any(r => r.ShouldRetry) && notification.RetryCount < 3)
                {
                    notification.Status = NotificationStatus.Pending;
                    notification.RetryCount++;
                }

                await notificationRepository.UpdateAsync(notification, cancellationToken);
                await notificationRepository.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Notification {NotificationId} processed. Sent to {SuccessCount}/{TotalCount} devices",
                    notification.Id, successCount, devices.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing notification {NotificationId}", notification.Id);

                notification.Status = NotificationStatus.Failed;
                notification.ErrorMessage = ex.Message;
                notification.RetryCount++;

                if (notification.RetryCount < 3)
                {
                    notification.Status = NotificationStatus.Pending;
                }

                await notificationRepository.UpdateAsync(notification, cancellationToken);
                await notificationRepository.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private async Task ProcessExpiredNotificationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var notificationRepository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();

        var expiredNotifications = await notificationRepository.GetExpiredNotificationsAsync(cancellationToken);

        if (expiredNotifications.Any())
        {
            _logger.LogInformation("Marking {Count} notifications as expired", expiredNotifications.Count);

            foreach (var notification in expiredNotifications)
            {
                notification.Status = NotificationStatus.Expired;
                notification.ErrorMessage = "Notification expired before being sent";
                await notificationRepository.UpdateAsync(notification, cancellationToken);
            }

            await notificationRepository.SaveChangesAsync(cancellationToken);
        }
    }
}
