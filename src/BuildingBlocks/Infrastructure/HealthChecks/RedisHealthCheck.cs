using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace BuildingBlocks.Infrastructure.HealthChecks;

/// <summary>
/// Health check for Redis connectivity
/// </summary>
public class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer _connectionMultiplexer;

    public RedisHealthCheck(IConnectionMultiplexer connectionMultiplexer)
    {
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_connectionMultiplexer.IsConnected)
            {
                return HealthCheckResult.Unhealthy(
                    "Redis connection is not established.",
                    data: new Dictionary<string, object>
                    {
                        { "is_connected", false }
                    });
            }

            var database = _connectionMultiplexer.GetDatabase();

            // Try to ping Redis
            var pingTime = await database.PingAsync();

            var endpoints = _connectionMultiplexer.GetEndPoints();
            var serverInfo = new List<object>();

            foreach (var endpoint in endpoints)
            {
                var server = _connectionMultiplexer.GetServer(endpoint);
                serverInfo.Add(new
                {
                    endpoint = endpoint.ToString(),
                    is_connected = server.IsConnected,
                    version = server.Version?.ToString() ?? "Unknown"
                });
            }

            var data = new Dictionary<string, object>
            {
                { "is_connected", true },
                { "ping_time_ms", pingTime.TotalMilliseconds },
                { "servers", serverInfo }
            };

            return HealthCheckResult.Healthy(
                $"Redis is accessible. Ping time: {pingTime.TotalMilliseconds:F2}ms",
                data: data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Redis is not accessible.",
                ex,
                new Dictionary<string, object>
                {
                    { "is_connected", false },
                    { "error", ex.Message }
                });
        }
    }
}
