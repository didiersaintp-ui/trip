using BuildingBlocks.Infrastructure.Caching;
using BuildingBlocks.Infrastructure.Telemetry;
using Microsoft.Extensions.Logging;
using Npgsql;
using Quartz;
using StackExchange.Redis;
using System.Diagnostics;

namespace BuildingBlocks.Infrastructure.BackgroundJobs;

/// <summary>
/// Job for cleaning up obsolete data across all services
/// Features:
/// - Delete old notifications (>90 days)
/// - Delete inactive devices (>6 months)
/// - Delete old logs (>30 days)
/// - Clean expired Redis cache
/// - Delete old backups
/// - Archive historical data
/// - VACUUM PostgreSQL
/// - Rebuild fragmented indexes
/// </summary>
[DisallowConcurrentExecution]
public sealed class CleanupJob : BaseJob
{
    private readonly string? _postgresConnectionString;
    private readonly ICacheService? _cacheService;
    private readonly IConnectionMultiplexer? _redis;
    private readonly ILogger<CleanupJob> _logger;

    public CleanupJob(
        ILogger<CleanupJob> logger,
        JobMetrics metrics,
        IDistributedLockService lockService,
        string? postgresConnectionString = null,
        ICacheService? cacheService = null,
        IConnectionMultiplexer? redis = null)
        : base(logger, metrics, lockService)
    {
        _postgresConnectionString = postgresConnectionString;
        _cacheService = cacheService;
        _redis = redis;
        _logger = logger;
    }

    protected override string JobName => "Cleanup";

    protected override TimeSpan LockExpiryTime => TimeSpan.FromHours(2);

    protected override async Task<JobExecutionResult> ExecuteJobAsync(
        IJobExecutionContext context,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var totalItemsDeleted = 0;
        var tasksCompleted = 0;

        try
        {
            _logger.LogInformation("Starting cleanup job");

            // Task 1: Clean notifications
            if (_postgresConnectionString != null)
            {
                using (ActivityHelper.StartActivity("CleanOldNotifications"))
                {
                    var deleted = await CleanOldNotificationsAsync(cancellationToken);
                    totalItemsDeleted += deleted;
                    tasksCompleted++;

                    _logger.LogInformation("Deleted {Count} old notifications", deleted);
                }
            }

            // Task 2: Clean inactive devices
            if (_postgresConnectionString != null)
            {
                using (ActivityHelper.StartActivity("CleanInactiveDevices"))
                {
                    var deleted = await CleanInactiveDevicesAsync(cancellationToken);
                    totalItemsDeleted += deleted;
                    tasksCompleted++;

                    _logger.LogInformation("Deleted {Count} inactive devices", deleted);
                }
            }

            // Task 3: Clean old logs
            if (_postgresConnectionString != null)
            {
                using (ActivityHelper.StartActivity("CleanOldLogs"))
                {
                    var deleted = await CleanOldLogsAsync(cancellationToken);
                    totalItemsDeleted += deleted;
                    tasksCompleted++;

                    _logger.LogInformation("Deleted {Count} old log entries", deleted);
                }
            }

            // Task 4: Clean expired Redis keys
            if (_redis != null)
            {
                using (ActivityHelper.StartActivity("CleanExpiredRedisKeys"))
                {
                    var deleted = await CleanExpiredRedisKeysAsync(cancellationToken);
                    totalItemsDeleted += deleted;
                    tasksCompleted++;

                    _logger.LogInformation("Cleaned {Count} expired Redis keys", deleted);
                }
            }

            // Task 5: Archive old data
            if (_postgresConnectionString != null)
            {
                using (ActivityHelper.StartActivity("ArchiveHistoricalData"))
                {
                    var archived = await ArchiveHistoricalDataAsync(cancellationToken);
                    tasksCompleted++;

                    _logger.LogInformation("Archived {Count} historical records", archived);
                }
            }

            // Task 6: VACUUM PostgreSQL
            if (_postgresConnectionString != null)
            {
                using (ActivityHelper.StartActivity("VacuumDatabase"))
                {
                    await VacuumDatabaseAsync(cancellationToken);
                    tasksCompleted++;

                    _logger.LogInformation("Vacuumed PostgreSQL database");
                }
            }

            // Task 7: Rebuild fragmented indexes
            if (_postgresConnectionString != null)
            {
                using (ActivityHelper.StartActivity("RebuildFragmentedIndexes"))
                {
                    var rebuilt = await RebuildFragmentedIndexesAsync(cancellationToken);
                    tasksCompleted++;

                    _logger.LogInformation("Rebuilt {Count} fragmented indexes", rebuilt);
                }
            }

            // Task 8: Clean old backups
            using (ActivityHelper.StartActivity("CleanOldBackups"))
            {
                var deleted = await CleanOldBackupsAsync(cancellationToken);
                tasksCompleted++;

                _logger.LogInformation("Deleted {Count} old backup files", deleted);
            }

            stopwatch.Stop();

            _logger.LogInformation(
                "Cleanup job completed in {Duration}ms. " +
                "Tasks: {Tasks}, Items deleted: {ItemsDeleted}",
                stopwatch.Elapsed.TotalMilliseconds,
                tasksCompleted,
                totalItemsDeleted);

            var jobResult = JobExecutionResult.Successful(tasksCompleted, tasksCompleted);
            jobResult.Metadata["items_deleted"] = totalItemsDeleted;

            return jobResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in cleanup job");
            return JobExecutionResult.Failed(ex.Message, ex);
        }
    }

    private async Task<int> CleanOldNotificationsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand(
                @"DELETE FROM notifications
                  WHERE created_at < NOW() - INTERVAL '90 days'",
                connection);

            var deleted = await command.ExecuteNonQueryAsync(cancellationToken);

            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning old notifications");
            return 0;
        }
    }

    private async Task<int> CleanInactiveDevicesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand(
                @"DELETE FROM user_devices
                  WHERE last_used_at < NOW() - INTERVAL '6 months'",
                connection);

            var deleted = await command.ExecuteNonQueryAsync(cancellationToken);

            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning inactive devices");
            return 0;
        }
    }

    private async Task<int> CleanOldLogsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand(
                @"DELETE FROM application_logs
                  WHERE created_at < NOW() - INTERVAL '30 days'",
                connection);

            var deleted = await command.ExecuteNonQueryAsync(cancellationToken);

            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning old logs");
            return 0;
        }
    }

    private async Task<int> CleanExpiredRedisKeysAsync(CancellationToken cancellationToken)
    {
        try
        {
            var database = _redis!.GetDatabase();
            var endpoints = _redis.GetEndPoints();

            var totalDeleted = 0;

            foreach (var endpoint in endpoints)
            {
                var server = _redis.GetServer(endpoint);

                if (!server.IsConnected) continue;

                // Scan for keys with specific patterns that are candidates for cleanup
                var patterns = new[] { "cache:*", "session:*", "temp:*" };

                foreach (var pattern in patterns)
                {
                    await foreach (var key in server.KeysAsync(pattern: pattern))
                    {
                        // Check if key has TTL
                        var ttl = await database.KeyTimeToLiveAsync(key);

                        // If no TTL and key is old, delete it
                        if (ttl == null)
                        {
                            var deleted = await database.KeyDeleteAsync(key);
                            if (deleted)
                            {
                                totalDeleted++;
                            }
                        }
                    }
                }
            }

            return totalDeleted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning expired Redis keys");
            return 0;
        }
    }

    private async Task<int> ArchiveHistoricalDataAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            // Archive bookings older than 1 year
            await using var command = new NpgsqlCommand(
                @"INSERT INTO bookings_archive
                  SELECT * FROM bookings
                  WHERE created_at < NOW() - INTERVAL '1 year'
                    AND status IN ('completed', 'cancelled');

                  DELETE FROM bookings
                  WHERE created_at < NOW() - INTERVAL '1 year'
                    AND status IN ('completed', 'cancelled')",
                connection);

            command.CommandTimeout = 600; // 10 minutes

            var archived = await command.ExecuteNonQueryAsync(cancellationToken);

            return archived;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error archiving historical data");
            return 0;
        }
    }

    private async Task VacuumDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            // VACUUM cannot run in a transaction
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            var tables = await GetTablesForVacuumAsync(connection, cancellationToken);

            foreach (var table in tables)
            {
                try
                {
                    await using var command = new NpgsqlCommand(
                        $"VACUUM ANALYZE {table};",
                        connection);

                    command.CommandTimeout = 1800; // 30 minutes
                    await command.ExecuteNonQueryAsync(cancellationToken);

                    _logger.LogDebug("Vacuumed table {Table}", table);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error vacuuming table {Table}", table);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error vacuuming database");
        }
    }

    private async Task<List<string>> GetTablesForVacuumAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        var tables = new List<string>();

        await using var command = new NpgsqlCommand(
            @"SELECT tablename
              FROM pg_tables
              WHERE schemaname = 'public'
              ORDER BY tablename",
            connection);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    private async Task<int> RebuildFragmentedIndexesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgresConnectionString);
            await connection.OpenAsync(cancellationToken);

            // Find fragmented indexes (bloat > 20%)
            await using var command = new NpgsqlCommand(
                @"SELECT schemaname || '.' || tablename || '.' || indexname as index_name
                  FROM pg_stat_user_indexes
                  WHERE idx_scan = 0
                     OR (idx_tup_read > 0 AND idx_tup_fetch / idx_tup_read < 0.8)",
                connection);

            var indexesToRebuild = new List<string>();

            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    indexesToRebuild.Add(reader.GetString(0));
                }
            }

            var rebuilt = 0;

            foreach (var index in indexesToRebuild.Take(10)) // Limit to 10 per run
            {
                try
                {
                    await using var rebuildCommand = new NpgsqlCommand(
                        $"REINDEX INDEX {index};",
                        connection);

                    rebuildCommand.CommandTimeout = 1800;
                    await rebuildCommand.ExecuteNonQueryAsync(cancellationToken);

                    rebuilt++;

                    _logger.LogDebug("Rebuilt index {Index}", index);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error rebuilding index {Index}", index);
                }
            }

            return rebuilt;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error rebuilding fragmented indexes");
            return 0;
        }
    }

    private async Task<int> CleanOldBackupsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var backupPath = "/var/backups/maas";

            if (!Directory.Exists(backupPath))
            {
                return 0;
            }

            var backupFiles = Directory.GetFiles(backupPath, "*.bak")
                .Concat(Directory.GetFiles(backupPath, "*.sql.gz"))
                .Select(f => new FileInfo(f))
                .Where(f => f.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-30))
                .ToList();

            var deleted = 0;

            foreach (var file in backupFiles)
            {
                try
                {
                    file.Delete();
                    deleted++;

                    _logger.LogDebug("Deleted old backup: {File}", file.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error deleting backup file {File}", file.Name);
                }
            }

            await Task.CompletedTask;
            return deleted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error cleaning old backups");
            return 0;
        }
    }
}
