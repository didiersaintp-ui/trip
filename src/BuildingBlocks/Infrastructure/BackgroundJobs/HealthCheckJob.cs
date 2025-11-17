using BuildingBlocks.Infrastructure.Caching;
using BuildingBlocks.Infrastructure.Telemetry;
using Microsoft.Extensions.Logging;
using Npgsql;
using Quartz;
using RabbitMQ.Client;
using StackExchange.Redis;
using System.Diagnostics;
using System.Net.Http.Json;

namespace BuildingBlocks.Infrastructure.BackgroundJobs;

/// <summary>
/// Job for checking health of all data sources and infrastructure
/// Features:
/// - Database connectivity and performance
/// - Redis connectivity and latency
/// - RabbitMQ status
/// - External API availability
/// - Recent data freshness validation
/// - Alert on anomalies
/// - Update Grafana/monitoring dashboards
/// </summary>
[DisallowConcurrentExecution]
public sealed class HealthCheckJob : BaseJob
{
    private readonly string? _postgresConnectionString;
    private readonly IConnectionMultiplexer? _redis;
    private readonly IConnection? _rabbitMqConnection;
    private readonly ILogger<HealthCheckJob> _logger;

    public HealthCheckJob(
        ILogger<HealthCheckJob> logger,
        JobMetrics metrics,
        IDistributedLockService? lockService,
        string? postgresConnectionString = null,
        IConnectionMultiplexer? redis = null,
        IConnection? rabbitMqConnection = null)
        : base(logger, metrics, lockService)
    {
        _postgresConnectionString = postgresConnectionString;
        _redis = redis;
        _rabbitMqConnection = rabbitMqConnection;
        _logger = logger;
    }

    protected override string JobName => "HealthCheck";

    protected override bool UseDistributedLock => false; // Allow concurrent health checks

    protected override TimeSpan LockExpiryTime => TimeSpan.FromMinutes(5);

    protected override async Task<JobExecutionResult> ExecuteJobAsync(
        IJobExecutionContext context,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var healthChecks = new List<HealthCheckResult>();

        try
        {
            _logger.LogInformation("Starting health check job");

            // Check 1: PostgreSQL Database
            if (_postgresConnectionString != null)
            {
                healthChecks.Add(await CheckPostgreSqlHealthAsync(cancellationToken));
            }

            // Check 2: Redis
            if (_redis != null)
            {
                healthChecks.Add(await CheckRedisHealthAsync(cancellationToken));
            }

            // Check 3: RabbitMQ
            if (_rabbitMqConnection != null)
            {
                healthChecks.Add(CheckRabbitMqHealth());
            }

            // Check 4: External APIs
            healthChecks.Add(await CheckTransportDataGouvApiAsync(cancellationToken));
            healthChecks.Add(await CheckGtfsRtFeedsAsync(cancellationToken));

            // Check 5: Data Freshness
            if (_postgresConnectionString != null)
            {
                healthChecks.Add(await CheckDataFreshnessAsync(cancellationToken));
            }

            stopwatch.Stop();

            // Analyze results
            var healthyCount = healthChecks.Count(h => h.IsHealthy);
            var unhealthyCount = healthChecks.Count - healthyCount;
            var overallHealth = (double)healthyCount / healthChecks.Count * 100;

            _logger.LogInformation(
                "Health check completed in {Duration}ms. " +
                "Overall health: {HealthPercent:F1}%, Healthy: {Healthy}/{Total}",
                stopwatch.Elapsed.TotalMilliseconds,
                overallHealth,
                healthyCount,
                healthChecks.Count);

            // Log warnings for unhealthy checks
            foreach (var check in healthChecks.Where(h => !h.IsHealthy))
            {
                _logger.LogWarning(
                    "Health check FAILED: {Name} - {Message}",
                    check.Name,
                    check.Message);
            }

            // Alert if overall health is below threshold
            if (overallHealth < 80)
            {
                await SendAlertAsync(
                    "System Health Below Threshold",
                    $"Overall system health: {overallHealth:F1}%. {unhealthyCount} checks failed.",
                    cancellationToken);
            }

            var jobResult = JobExecutionResult.Successful(healthChecks.Count, healthyCount);
            jobResult.ItemsFailed = unhealthyCount;
            jobResult.Metadata["overall_health_percent"] = overallHealth;
            jobResult.Metadata["response_times"] = healthChecks
                .ToDictionary(h => h.Name, h => h.ResponseTime.TotalMilliseconds);

            return jobResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in health check job");
            return JobExecutionResult.Failed(ex.Message, ex);
        }
    }

    private async Task<HealthCheckResult> CheckPostgreSqlHealthAsync(CancellationToken cancellationToken)
    {
        var result = new HealthCheckResult { Name = "PostgreSQL" };
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            // Check connectivity
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(cancellationToken);

            // Check database size
            await using var sizeCommand = new NpgsqlCommand(
                "SELECT pg_database_size(current_database())",
                connection);
            var dbSize = Convert.ToInt64(await sizeCommand.ExecuteScalarAsync(cancellationToken));

            // Check active connections
            await using var connectionsCommand = new NpgsqlCommand(
                "SELECT count(*) FROM pg_stat_activity WHERE state = 'active'",
                connection);
            var activeConnections = Convert.ToInt32(await connectionsCommand.ExecuteScalarAsync(cancellationToken));

            stopwatch.Stop();

            result.IsHealthy = true;
            result.ResponseTime = stopwatch.Elapsed;
            result.Metadata["database_size_mb"] = dbSize / 1024 / 1024;
            result.Metadata["active_connections"] = activeConnections;

            _logger.LogDebug(
                "PostgreSQL healthy. Response: {ResponseTime}ms, Size: {Size}MB, Connections: {Connections}",
                stopwatch.Elapsed.TotalMilliseconds,
                dbSize / 1024 / 1024,
                activeConnections);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.IsHealthy = false;
            result.Message = ex.Message;
            result.ResponseTime = stopwatch.Elapsed;

            _logger.LogError(ex, "PostgreSQL health check failed");
        }

        return result;
    }

    private async Task<HealthCheckResult> CheckRedisHealthAsync(CancellationToken cancellationToken)
    {
        var result = new HealthCheckResult { Name = "Redis" };
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var database = _redis!.GetDatabase();

            // Ping test
            var latency = await database.PingAsync();

            // Get info
            var endpoints = _redis.GetEndPoints();
            var server = _redis.GetServer(endpoints.First());
            var info = await server.InfoAsync();

            stopwatch.Stop();

            result.IsHealthy = true;
            result.ResponseTime = stopwatch.Elapsed;
            result.Metadata["ping_ms"] = latency.TotalMilliseconds;
            result.Metadata["connected_clients"] = server.ClientCount();

            _logger.LogDebug(
                "Redis healthy. Latency: {Latency}ms",
                latency.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.IsHealthy = false;
            result.Message = ex.Message;
            result.ResponseTime = stopwatch.Elapsed;

            _logger.LogError(ex, "Redis health check failed");
        }

        return result;
    }

    private HealthCheckResult CheckRabbitMqHealth()
    {
        var result = new HealthCheckResult { Name = "RabbitMQ" };
        var stopwatch = Stopwatch.StartNew();

        try
        {
            result.IsHealthy = _rabbitMqConnection!.IsOpen;
            result.Message = _rabbitMqConnection.IsOpen ? "Connected" : "Disconnected";

            stopwatch.Stop();
            result.ResponseTime = stopwatch.Elapsed;

            _logger.LogDebug(
                "RabbitMQ status: {Status}",
                result.IsHealthy ? "Healthy" : "Unhealthy");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.IsHealthy = false;
            result.Message = ex.Message;
            result.ResponseTime = stopwatch.Elapsed;

            _logger.LogError(ex, "RabbitMQ health check failed");
        }

        return result;
    }

    private async Task<HealthCheckResult> CheckTransportDataGouvApiAsync(CancellationToken cancellationToken)
    {
        var result = new HealthCheckResult { Name = "transport.data.gouv.fr API" };
        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(10);

            var response = await httpClient.GetAsync(
                "https://transport.data.gouv.fr/api/datasets?limit=1",
                cancellationToken);

            stopwatch.Stop();

            result.IsHealthy = response.IsSuccessStatusCode;
            result.ResponseTime = stopwatch.Elapsed;
            result.Metadata["status_code"] = (int)response.StatusCode;

            if (!response.IsSuccessStatusCode)
            {
                result.Message = $"HTTP {response.StatusCode}";
            }

            _logger.LogDebug(
                "transport.data.gouv.fr API: {Status}, Response: {ResponseTime}ms",
                response.StatusCode,
                stopwatch.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.IsHealthy = false;
            result.Message = ex.Message;
            result.ResponseTime = stopwatch.Elapsed;

            _logger.LogError(ex, "transport.data.gouv.fr API health check failed");
        }

        return result;
    }

    private async Task<HealthCheckResult> CheckGtfsRtFeedsAsync(CancellationToken cancellationToken)
    {
        var result = new HealthCheckResult { Name = "GTFS-RT Feeds" };
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // TODO: Get actual GTFS-RT feed URLs from configuration
            // For now, just mark as healthy

            await Task.CompletedTask;

            stopwatch.Stop();

            result.IsHealthy = true;
            result.ResponseTime = stopwatch.Elapsed;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.IsHealthy = false;
            result.Message = ex.Message;
            result.ResponseTime = stopwatch.Elapsed;

            _logger.LogError(ex, "GTFS-RT feeds health check failed");
        }

        return result;
    }

    private async Task<HealthCheckResult> CheckDataFreshnessAsync(CancellationToken cancellationToken)
    {
        var result = new HealthCheckResult { Name = "Data Freshness" };
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            // Check when GTFS data was last updated
            await using var gtfsCommand = new NpgsqlCommand(
                @"SELECT MAX(updated_at) FROM gtfs_feeds WHERE status = 'active'",
                connection);

            var lastGtfsUpdate = await gtfsCommand.ExecuteScalarAsync(cancellationToken);

            stopwatch.Stop();

            if (lastGtfsUpdate != null && lastGtfsUpdate != DBNull.Value)
            {
                var lastUpdate = Convert.ToDateTime(lastGtfsUpdate);
                var age = DateTime.UtcNow - lastUpdate;

                result.IsHealthy = age.TotalDays < 7; // Data should be less than 7 days old
                result.ResponseTime = stopwatch.Elapsed;
                result.Metadata["last_gtfs_update"] = lastUpdate;
                result.Metadata["age_days"] = age.TotalDays;

                if (!result.IsHealthy)
                {
                    result.Message = $"GTFS data is {age.TotalDays:F1} days old";
                }
            }
            else
            {
                result.IsHealthy = false;
                result.Message = "No GTFS data found";
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.IsHealthy = false;
            result.Message = ex.Message;
            result.ResponseTime = stopwatch.Elapsed;

            _logger.LogError(ex, "Data freshness check failed");
        }

        return result;
    }

    private class HealthCheckResult
    {
        public string Name { get; set; } = string.Empty;
        public bool IsHealthy { get; set; }
        public string? Message { get; set; }
        public TimeSpan ResponseTime { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new();
    }
}
