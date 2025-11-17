using DataIngestor.Domain.Repositories;
using DataIngestor.Domain.Services;
using DataIngestor.Infrastructure.BackgroundJobs;
using DataIngestor.Infrastructure.Persistence;
using DataIngestor.Infrastructure.Repositories;
using DataIngestor.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using Quartz;

namespace DataIngestor.Infrastructure;

/// <summary>
/// Dependency injection configuration for the Infrastructure layer
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds Infrastructure layer services to the service collection
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<DataIngestorDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DataIngestorDb")
                ?? throw new InvalidOperationException("Connection string 'DataIngestorDb' not found");

            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.UseNetTopologySuite();
                npgsqlOptions.MigrationsHistoryTable("__efmigrations_history", "data_ingestor");
            });
        });

        // Add repositories
        services.AddScoped<IGtfsFeedRepository, GtfsFeedRepository>();
        services.AddScoped<INetworkRepository, NetworkRepository>();

        // Add services
        services.AddScoped<IGtfsParserService, GtfsParserService>();
        services.AddScoped<INetexParserService, NetexParserService>();
        services.AddScoped<IGtfsDownloaderService, GtfsDownloaderService>();

        // Add validators
        services.AddScoped<NeTExValidator>();

        // Add HTTP client with Polly retry policy
        services.AddHttpClient<IGtfsDownloaderService, GtfsDownloaderService>()
            .AddPolicyHandler(GetRetryPolicy());

        // Add Quartz for background jobs
        services.AddQuartz(q =>
        {
            q.UseMicrosoftDependencyInjectionJobFactory();

            // Configure GTFS sync job
            var jobKey = new JobKey("GtfsSyncJob");
            q.AddJob<GtfsSyncJob>(opts => opts.WithIdentity(jobKey));

            q.AddTrigger(opts => opts
                .ForJob(jobKey)
                .WithIdentity("GtfsSyncJob-trigger")
                .WithCronSchedule("0 0 2 * * ?") // Run daily at 2:00 AM
                .WithDescription("Daily GTFS feed synchronization"));
        });

        services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);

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
