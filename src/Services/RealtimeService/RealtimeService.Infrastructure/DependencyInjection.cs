using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using RealtimeService.Domain.Repositories;
using RealtimeService.Infrastructure.BackgroundServices;
using RealtimeService.Infrastructure.GtfsRealtime;
using RealtimeService.Infrastructure.Parsers;
using RealtimeService.Infrastructure.Persistence;
using RealtimeService.Infrastructure.Redis;
using RealtimeService.Infrastructure.Repositories;
using RealtimeService.Infrastructure.Siri;

namespace RealtimeService.Infrastructure;

/// <summary>
/// Dependency injection configuration for the RealtimeService Infrastructure layer
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds Infrastructure layer services to the service collection
    /// </summary>
    public static IServiceCollection AddRealtimeInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<RealtimeDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("RealtimeDb")
                ?? throw new InvalidOperationException("Connection string 'RealtimeDb' not found");

            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsHistoryTable("__efmigrations_history", "realtime");
            });
        });

        // Add Redis
        var redisConnection = configuration.GetConnectionString("Redis")
            ?? "localhost:6379";
        services.AddSingleton<RealtimeRedisService>(sp =>
            new RealtimeRedisService(redisConnection));

        // Add repositories
        services.AddScoped<IRealtimeRepository, RealtimeRepository>();

        // Add parsers
        services.AddScoped<GtfsRtParser>();
        services.AddScoped<SiriParser>();
        services.AddScoped<SiriParserService>();

        // Add validators
        services.AddScoped<SiriValidator>();

        // Add consumer services
        services.AddScoped<GtfsRtConsumerService>();
        services.AddScoped<SiriConsumerService>();

        // Add HTTP client with Polly retry policy
        services.AddHttpClient("RealtimeFeed")
            .AddPolicyHandler(GetRetryPolicy());

        // Add background services
        services.AddHostedService<GtfsRtPollingService>();
        services.AddHostedService<SiriPollingService>();

        return services;
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    // Logging can be added here if needed
                });
    }
}
