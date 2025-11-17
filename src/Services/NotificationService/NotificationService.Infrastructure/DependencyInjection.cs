using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.Services;
using NotificationService.Infrastructure.BackgroundServices;
using NotificationService.Infrastructure.Email;
using NotificationService.Infrastructure.Persistence;
using NotificationService.Infrastructure.Push;
using NotificationService.Infrastructure.Repositories;

namespace NotificationService.Infrastructure;

/// <summary>
/// Extension pour l'injection de dépendances de l'Infrastructure layer
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<NotificationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("NotificationDb"),
                b => b.MigrationsAssembly(typeof(NotificationDbContext).Assembly.FullName)));

        // Repositories
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();

        // Services
        services.AddSingleton<IPushNotificationService, FcmService>();
        services.AddScoped<IEmailService, SmtpEmailService>();

        // Background Services
        services.AddHostedService<NotificationQueueProcessor>();
        services.AddHostedService<CleanupService>();

        // Redis Cache (optionnel)
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "NotificationService_";
            });
        }

        return services;
    }
}
