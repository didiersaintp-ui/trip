using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using Refit;
using RoutingService.Application.Handlers;
using RoutingService.Domain.Services;
using RoutingService.Infrastructure.Caching;
using RoutingService.Infrastructure.Engines;
using RoutingService.Infrastructure.Enrichment;
using RoutingService.Infrastructure.Persistence;
using RoutingService.Infrastructure.Services;
using StackExchange.Redis;

namespace RoutingService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        services.AddDbContext<RoutingDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("RoutingDb"),
                b => b.MigrationsAssembly(typeof(RoutingDbContext).Assembly.FullName)));

        // Redis
        var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(
            ConnectionMultiplexer.Connect(redisConnection));

        // Repositories
        services.AddScoped<IItineraryRepository, ItineraryRepository>();

        // Routing Engines
        services.AddRefitClient<IOpenTripPlannerApi>()
            .ConfigureHttpClient(c =>
            {
                var baseUrl = configuration["OpenTripPlanner:BaseUrl"] ?? "http://localhost:8080";
                c.BaseAddress = new Uri(baseUrl);
                c.Timeout = TimeSpan.FromSeconds(30);
            })
            .AddPolicyHandler(GetRetryPolicy());

        services.AddRefitClient<IOsrmApi>()
            .ConfigureHttpClient(c =>
            {
                var baseUrl = configuration["OSRM:BaseUrl"] ?? "http://localhost:5000";
                c.BaseAddress = new Uri(baseUrl);
                c.Timeout = TimeSpan.FromSeconds(30);
            })
            .AddPolicyHandler(GetRetryPolicy());

        services.AddScoped<IRoutingEngine, OpenTripPlannerClient>();
        services.AddScoped<IRoutingEngine, OsrmClient>();

        // Services
        services.AddScoped<IMultiCriteriaOptimizer, MultiCriteriaOptimizer>();
        services.AddScoped<IRoutingOrchestrator, RoutingOrchestrator>();

        // Enrichment services
        services.AddScoped<CarbonCalculator>();
        services.AddScoped<CalorieCalculator>();
        services.AddScoped<ComfortScorer>();
        services.AddScoped<FareEnricher>();
        services.AddScoped<RealtimeEnricher>();

        // Caching
        services.AddSingleton<RoutingCacheService>();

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
                    Console.WriteLine($"Retry {retryCount} after {timespan.TotalSeconds}s");
                });
    }
}
