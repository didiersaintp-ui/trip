using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BuildingBlocks.Infrastructure.HealthChecks;

/// <summary>
/// Health check for database connectivity
/// </summary>
public class DatabaseHealthCheck<TDbContext> : IHealthCheck
    where TDbContext : DbContext
{
    private readonly TDbContext _dbContext;

    public DatabaseHealthCheck(TDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Try to connect to the database
            await _dbContext.Database.CanConnectAsync(cancellationToken);

            // Check if there are pending migrations
            var pendingMigrations = await _dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
            var hasPendingMigrations = pendingMigrations.Any();

            var data = new Dictionary<string, object>
            {
                { "database", _dbContext.Database.GetDbConnection().Database },
                { "connection_state", _dbContext.Database.GetDbConnection().State.ToString() },
                { "has_pending_migrations", hasPendingMigrations }
            };

            if (hasPendingMigrations)
            {
                data.Add("pending_migrations", pendingMigrations.ToList());
            }

            return hasPendingMigrations
                ? HealthCheckResult.Degraded(
                    "Database is accessible but has pending migrations.",
                    data: data)
                : HealthCheckResult.Healthy(
                    "Database is accessible and up to date.",
                    data: data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Database is not accessible.",
                ex,
                new Dictionary<string, object>
                {
                    { "error", ex.Message }
                });
        }
    }
}
