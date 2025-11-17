using Microsoft.Extensions.Diagnostics.HealthChecks;
using RealtimeService.Infrastructure.Redis;

namespace RealtimeService.API.Hubs;

/// <summary>
/// Health check for Redis connection
/// </summary>
public class RedisHealthCheck : IHealthCheck
{
    private readonly RealtimeRedisService _redisService;

    public RedisHealthCheck(RealtimeRedisService redisService)
    {
        _redisService = redisService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var isHealthy = await _redisService.IsHealthyAsync();
            return isHealthy
                ? HealthCheckResult.Healthy("Redis is responsive")
                : HealthCheckResult.Unhealthy("Redis is not responsive");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Redis connection failed", ex);
        }
    }
}
