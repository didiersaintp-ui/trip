using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using RealtimeService.Domain.Services;

namespace RealtimeService.Infrastructure.HealthChecks;

/// <summary>
/// Comprehensive health check for all realtime data source clients
/// </summary>
public class RealtimeSourcesHealthCheck : IHealthCheck
{
    private readonly ILogger<RealtimeSourcesHealthCheck> _logger;
    private readonly IPrimIdfmClient? _primIdfmClient;
    private readonly IGbfsClient? _gbfsClient;

    public RealtimeSourcesHealthCheck(
        ILogger<RealtimeSourcesHealthCheck> logger,
        IPrimIdfmClient? primIdfmClient = null,
        IGbfsClient? gbfsClient = null)
    {
        _logger = logger;
        _primIdfmClient = primIdfmClient;
        _gbfsClient = gbfsClient;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Checking health of all realtime data sources");

        var results = new Dictionary<string, object>();
        var unhealthySources = new List<string>();

        // Check PRIM IDFM
        if (_primIdfmClient != null)
        {
            var health = await CheckSourceAsync(
                "PRIM IDFM",
                () => _primIdfmClient.CheckHealthAsync(cancellationToken),
                cancellationToken);

            results[_primIdfmClient.DataSourceName] = health;

            if (!health.IsHealthy)
                unhealthySources.Add(_primIdfmClient.DataSourceName);
        }

        // Check GBFS
        if (_gbfsClient != null)
        {
            var health = await CheckSourceAsync(
                "GBFS",
                () => _gbfsClient.CheckHealthAsync(cancellationToken),
                cancellationToken);

            results[_gbfsClient.DataSourceName] = health;

            if (!health.IsHealthy)
                unhealthySources.Add(_gbfsClient.DataSourceName);
        }

        // Determine overall health status
        if (unhealthySources.Any())
        {
            var message = $"Realtime data sources unavailable: {string.Join(", ", unhealthySources)}";
            _logger.LogError(message);
            return HealthCheckResult.Unhealthy(message, data: results);
        }

        _logger.LogInformation("All realtime data sources are healthy");
        return HealthCheckResult.Healthy("All realtime data sources are operational", data: results);
    }

    private async Task<HealthStatus> CheckSourceAsync(
        string sourceName,
        Func<Task<bool>> healthCheckFunc,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Checking health of {Source}", sourceName);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var isHealthy = await healthCheckFunc();
            sw.Stop();

            var status = new HealthStatus
            {
                IsHealthy = isHealthy,
                Message = isHealthy ? "OK" : "Unavailable",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };

            _logger.LogDebug(
                "{Source} health: {IsHealthy} - {Message} ({ResponseTime}ms)",
                sourceName,
                status.IsHealthy,
                status.Message,
                sw.ElapsedMilliseconds);

            return status;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking health of {Source}", sourceName);
            return new HealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow
            };
        }
    }

    public class HealthStatus
    {
        public bool IsHealthy { get; set; }
        public string? Message { get; set; }
        public DateTime CheckedAt { get; set; }
        public TimeSpan? ResponseTime { get; set; }
    }
}
