using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NotificationService.Domain.Repositories;

namespace NotificationService.Infrastructure.BackgroundServices;

/// <summary>
/// Background service pour nettoyer les anciennes données
/// </summary>
public class CleanupService : BackgroundService
{
    private readonly ILogger<CleanupService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(24);

    public CleanupService(
        ILogger<CleanupService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Cleanup Service started");

        // Attendre un peu avant de commencer
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOldNotificationsAsync(stoppingToken);
                await CleanupInactiveDevicesAsync(stoppingToken);
                await CleanupExpiredSubscriptionsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during cleanup");
            }

            await Task.Delay(_cleanupInterval, stoppingToken);
        }

        _logger.LogInformation("Cleanup Service stopped");
    }

    private async Task CleanupOldNotificationsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var notificationRepository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();

        // Supprimer les notifications de plus de 90 jours
        var cutoffDate = DateTime.UtcNow.AddDays(-90);
        await notificationRepository.DeleteOlderThanAsync(cutoffDate, cancellationToken);

        _logger.LogInformation("Deleted old notifications (older than {CutoffDate})", cutoffDate);
    }

    private async Task CleanupInactiveDevicesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var deviceRepository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();

        // Supprimer les devices inactifs depuis plus de 6 mois
        var cutoffDate = DateTime.UtcNow.AddMonths(-6);
        await deviceRepository.DeleteInactiveDevicesAsync(cutoffDate, cancellationToken);

        _logger.LogInformation("Deleted inactive devices (inactive since {CutoffDate})", cutoffDate);
    }

    private async Task CleanupExpiredSubscriptionsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var subscriptionRepository = scope.ServiceProvider.GetRequiredService<ISubscriptionRepository>();

        await subscriptionRepository.DeleteExpiredSubscriptionsAsync(cancellationToken);

        _logger.LogInformation("Deleted expired subscriptions");
    }
}
