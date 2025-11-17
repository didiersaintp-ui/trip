using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.Infrastructure.HealthChecks;

/// <summary>
/// Extension methods for registering health checks
/// </summary>
public static class HealthCheckExtensions
{
    /// <summary>
    /// Add database health check
    /// </summary>
    public static IHealthChecksBuilder AddDatabaseHealthCheck<TDbContext>(
        this IHealthChecksBuilder builder,
        string name = "database",
        HealthStatus? failureStatus = null,
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null)
        where TDbContext : DbContext
    {
        return builder.AddCheck<DatabaseHealthCheck<TDbContext>>(
            name,
            failureStatus,
            tags,
            timeout);
    }

    /// <summary>
    /// Add Redis health check
    /// </summary>
    public static IHealthChecksBuilder AddRedisHealthCheck(
        this IHealthChecksBuilder builder,
        string name = "redis",
        HealthStatus? failureStatus = null,
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null)
    {
        return builder.AddCheck<RedisHealthCheck>(
            name,
            failureStatus,
            tags,
            timeout);
    }

    /// <summary>
    /// Add RabbitMQ health check
    /// </summary>
    public static IHealthChecksBuilder AddRabbitMQHealthCheck(
        this IHealthChecksBuilder builder,
        string name = "rabbitmq",
        HealthStatus? failureStatus = null,
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null)
    {
        return builder.AddCheck<RabbitMQHealthCheck>(
            name,
            failureStatus,
            tags,
            timeout);
    }

    /// <summary>
    /// Add all common infrastructure health checks
    /// </summary>
    public static IHealthChecksBuilder AddCommonInfrastructureHealthChecks<TDbContext>(
        this IHealthChecksBuilder builder)
        where TDbContext : DbContext
    {
        return builder
            .AddDatabaseHealthCheck<TDbContext>(tags: new[] { "database", "ready" })
            .AddRedisHealthCheck(tags: new[] { "cache", "ready" })
            .AddRabbitMQHealthCheck(tags: new[] { "messaging", "ready" });
    }
}
