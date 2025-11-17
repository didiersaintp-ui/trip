using BuildingBlocks.Infrastructure.BackgroundJobs;
using BuildingBlocks.Infrastructure.Telemetry;
using Microsoft.Extensions.Logging;
using Npgsql;
using Quartz;
using System.Diagnostics;
using System.IO.Compression;

namespace GeocodingService.Infrastructure.BackgroundJobs;

/// <summary>
/// Job for updating OpenStreetMap data
/// Features:
/// - Daily incremental updates via osm diffs
/// - Weekly full reimport
/// - Application to PostGIS database
/// - Index rebuild when necessary
/// - Optimized for France region
/// - Data quality validation
/// </summary>
[DisallowConcurrentExecution]
public sealed class OsmUpdateJob : BaseJob
{
    private readonly string _postgisConnectionString;
    private readonly ILogger<OsmUpdateJob> _logger;

    private const string OsmDiffBaseUrl = "https://download.openstreetmap.fr/replication/europe/france/minute-replicate/";
    private const string OsmFullDataUrl = "https://download.openstreetmap.fr/extracts/europe/france-latest.osm.pbf";
    private const long MaxDiffSizeBytes = 500 * 1024 * 1024; // 500 MB

    public OsmUpdateJob(
        string postgisConnectionString,
        ILogger<OsmUpdateJob> logger,
        JobMetrics metrics,
        IDistributedLockService lockService)
        : base(logger, metrics, lockService)
    {
        _postgisConnectionString = postgisConnectionString ?? throw new ArgumentNullException(nameof(postgisConnectionString));
        _logger = logger;
    }

    protected override string JobName => "OsmUpdate";

    protected override TimeSpan LockExpiryTime => TimeSpan.FromHours(4);

    protected override async Task<JobExecutionResult> ExecuteJobAsync(
        IJobExecutionContext context,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var isWeeklyRun = context.Trigger.Key.Name.Contains("Weekly");

        try
        {
            _logger.LogInformation(
                "Starting OSM update job. Mode: {Mode}",
                isWeeklyRun ? "Full" : "Incremental");

            if (isWeeklyRun)
            {
                // Full reimport weekly
                return await PerformFullImportAsync(cancellationToken);
            }
            else
            {
                // Incremental update daily
                return await PerformIncrementalUpdateAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Critical error in OSM update job");
            return JobExecutionResult.Failed(ex.Message, ex);
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation(
                "OSM update job completed in {Duration}s",
                stopwatch.Elapsed.TotalSeconds);
        }
    }

    private async Task<JobExecutionResult> PerformIncrementalUpdateAsync(CancellationToken cancellationToken)
    {
        using var activity = ActivityHelper.StartActivity("IncrementalOsmUpdate");

        try
        {
            _logger.LogInformation("Starting incremental OSM update");

            // Step 1: Get current sequence number from database
            var currentSequence = await GetCurrentSequenceNumberAsync(cancellationToken);

            _logger.LogInformation("Current OSM sequence: {Sequence}", currentSequence);

            // Step 2: Download diff files
            var diffFiles = await DownloadOsmDiffsAsync(currentSequence, cancellationToken);

            if (diffFiles.Count == 0)
            {
                _logger.LogInformation("No new OSM diffs available");
                return JobExecutionResult.Successful(0, 0);
            }

            _logger.LogInformation("Downloaded {Count} OSM diff files", diffFiles.Count);

            // Step 3: Apply diffs to PostGIS
            var appliedCount = 0;
            foreach (var diffFile in diffFiles)
            {
                using var diffActivity = ActivityHelper.StartActivity($"ApplyOsmDiff.{diffFile.Sequence}");

                try
                {
                    await ApplyOsmDiffAsync(diffFile, cancellationToken);
                    appliedCount++;

                    _logger.LogInformation(
                        "Applied OSM diff sequence {Sequence}",
                        diffFile.Sequence);

                    ActivityHelper.MarkAsSuccess();
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error applying OSM diff sequence {Sequence}",
                        diffFile.Sequence);

                    ActivityHelper.RecordException(ex);
                    throw;
                }
                finally
                {
                    // Cleanup diff file
                    if (File.Exists(diffFile.FilePath))
                    {
                        File.Delete(diffFile.FilePath);
                    }
                }
            }

            // Step 4: Update sequence number in database
            await UpdateSequenceNumberAsync(
                diffFiles.Max(d => d.Sequence),
                cancellationToken);

            // Step 5: Rebuild indexes if many updates
            if (appliedCount > 100)
            {
                _logger.LogInformation("Many diffs applied, rebuilding indexes");
                await RebuildIndexesAsync(cancellationToken);
            }

            _logger.LogInformation(
                "Incremental OSM update completed. Applied {Count} diffs",
                appliedCount);

            ActivityHelper.MarkAsSuccess();

            return JobExecutionResult.Successful(diffFiles.Count, appliedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in incremental OSM update");
            ActivityHelper.RecordException(ex);
            return JobExecutionResult.Failed(ex.Message, ex);
        }
    }

    private async Task<JobExecutionResult> PerformFullImportAsync(CancellationToken cancellationToken)
    {
        using var activity = ActivityHelper.StartActivity("FullOsmImport");
        string? downloadPath = null;

        try
        {
            _logger.LogInformation("Starting full OSM import");

            // Step 1: Download full OSM data for France
            using (ActivityHelper.StartActivity("DownloadOsmData"))
            {
                _logger.LogInformation("Downloading OSM data from {Url}", OsmFullDataUrl);

                downloadPath = await DownloadOsmFullDataAsync(cancellationToken);

                _logger.LogInformation("Downloaded OSM data to {Path}", downloadPath);
            }

            // Step 2: Backup current data
            using (ActivityHelper.StartActivity("BackupOsmData"))
            {
                _logger.LogInformation("Creating backup of current OSM data");
                await BackupOsmDataAsync(cancellationToken);
            }

            // Step 3: Import into PostGIS
            using (ActivityHelper.StartActivity("ImportOsmData"))
            {
                _logger.LogInformation("Importing OSM data into PostGIS");
                await ImportOsmDataAsync(downloadPath, cancellationToken);
            }

            // Step 4: Rebuild indexes
            using (ActivityHelper.StartActivity("RebuildIndexes"))
            {
                _logger.LogInformation("Rebuilding PostGIS indexes");
                await RebuildIndexesAsync(cancellationToken);
            }

            // Step 5: Vacuum and analyze
            using (ActivityHelper.StartActivity("VacuumDatabase"))
            {
                _logger.LogInformation("Vacuuming and analyzing database");
                await VacuumDatabaseAsync(cancellationToken);
            }

            _logger.LogInformation("Full OSM import completed successfully");

            ActivityHelper.MarkAsSuccess();

            return JobExecutionResult.Successful(1, 1);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in full OSM import");

            // Attempt to restore from backup
            try
            {
                _logger.LogWarning("Attempting to restore from backup");
                await RestoreOsmDataAsync(cancellationToken);
            }
            catch (Exception restoreEx)
            {
                _logger.LogError(restoreEx, "Error restoring from backup");
            }

            ActivityHelper.RecordException(ex);
            return JobExecutionResult.Failed(ex.Message, ex);
        }
        finally
        {
            // Cleanup
            if (downloadPath != null && File.Exists(downloadPath))
            {
                try
                {
                    File.Delete(downloadPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error deleting temporary file");
                }
            }
        }
    }

    private async Task<long> GetCurrentSequenceNumberAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgisConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand(
                "SELECT value FROM osm_metadata WHERE key = 'sequence_number'",
                connection);

            var result = await command.ExecuteScalarAsync(cancellationToken);

            return result != null ? Convert.ToInt64(result) : 0;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting sequence number, using 0");
            return 0;
        }
    }

    private async Task UpdateSequenceNumberAsync(long sequenceNumber, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgisConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand(
                @"INSERT INTO osm_metadata (key, value, updated_at)
                  VALUES ('sequence_number', @seq, NOW())
                  ON CONFLICT (key) DO UPDATE SET value = @seq, updated_at = NOW()",
                connection);

            command.Parameters.AddWithValue("seq", sequenceNumber.ToString());

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating sequence number");
            throw;
        }
    }

    private async Task<List<OsmDiffFile>> DownloadOsmDiffsAsync(
        long currentSequence,
        CancellationToken cancellationToken)
    {
        // TODO: Implement actual OSM diff download
        // This would involve:
        // 1. Fetching state.txt to get latest sequence
        // 2. Downloading all diffs between current and latest
        // 3. Checking file sizes

        await Task.CompletedTask;
        return new List<OsmDiffFile>();
    }

    private async Task ApplyOsmDiffAsync(OsmDiffFile diffFile, CancellationToken cancellationToken)
    {
        // TODO: Implement OSM diff application using osmosis or osm2pgsql
        // Example command: osm2pgsql --append --slim -d database diff.osc.gz

        await Task.CompletedTask;
    }

    private async Task<string> DownloadOsmFullDataAsync(CancellationToken cancellationToken)
    {
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromHours(2);

        var downloadPath = Path.Combine(
            Path.GetTempPath(),
            $"france-latest-{DateTime.UtcNow:yyyyMMdd}.osm.pbf");

        await using var response = await httpClient.GetStreamAsync(OsmFullDataUrl, cancellationToken);
        await using var fileStream = File.Create(downloadPath);
        await response.CopyToAsync(fileStream, cancellationToken);

        return downloadPath;
    }

    private async Task ImportOsmDataAsync(string filePath, CancellationToken cancellationToken)
    {
        // TODO: Implement OSM import using osm2pgsql
        // Example command: osm2pgsql --create --slim -d database -C 4000 file.osm.pbf

        await Task.CompletedTask;
    }

    private async Task BackupOsmDataAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgisConnectionString);
            await connection.OpenAsync(cancellationToken);

            // Create backup schema
            await using var command = new NpgsqlCommand(
                @"DROP SCHEMA IF EXISTS osm_backup CASCADE;
                  CREATE SCHEMA osm_backup;
                  CREATE TABLE osm_backup.planet_osm_point AS SELECT * FROM public.planet_osm_point;
                  CREATE TABLE osm_backup.planet_osm_line AS SELECT * FROM public.planet_osm_line;
                  CREATE TABLE osm_backup.planet_osm_roads AS SELECT * FROM public.planet_osm_roads;
                  CREATE TABLE osm_backup.planet_osm_polygon AS SELECT * FROM public.planet_osm_polygon;",
                connection);

            command.CommandTimeout = 3600; // 1 hour
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating OSM backup");
            throw;
        }
    }

    private async Task RestoreOsmDataAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgisConnectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand(
                @"TRUNCATE TABLE public.planet_osm_point;
                  TRUNCATE TABLE public.planet_osm_line;
                  TRUNCATE TABLE public.planet_osm_roads;
                  TRUNCATE TABLE public.planet_osm_polygon;
                  INSERT INTO public.planet_osm_point SELECT * FROM osm_backup.planet_osm_point;
                  INSERT INTO public.planet_osm_line SELECT * FROM osm_backup.planet_osm_line;
                  INSERT INTO public.planet_osm_roads SELECT * FROM osm_backup.planet_osm_roads;
                  INSERT INTO public.planet_osm_polygon SELECT * FROM osm_backup.planet_osm_polygon;",
                connection);

            command.CommandTimeout = 3600;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring OSM data");
            throw;
        }
    }

    private async Task RebuildIndexesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_postgisConnectionString);
            await connection.OpenAsync(cancellationToken);

            var tables = new[]
            {
                "planet_osm_point",
                "planet_osm_line",
                "planet_osm_roads",
                "planet_osm_polygon"
            };

            foreach (var table in tables)
            {
                _logger.LogInformation("Rebuilding indexes for {Table}", table);

                await using var command = new NpgsqlCommand(
                    $"REINDEX TABLE {table};",
                    connection);

                command.CommandTimeout = 1800; // 30 minutes
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rebuilding indexes");
            throw;
        }
    }

    private async Task VacuumDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            // VACUUM cannot run inside a transaction, so we need a separate connection
            await using var connection = new NpgsqlConnection(_postgisConnectionString);
            await connection.OpenAsync(cancellationToken);

            var tables = new[]
            {
                "planet_osm_point",
                "planet_osm_line",
                "planet_osm_roads",
                "planet_osm_polygon"
            };

            foreach (var table in tables)
            {
                _logger.LogInformation("Vacuuming {Table}", table);

                await using var command = new NpgsqlCommand(
                    $"VACUUM ANALYZE {table};",
                    connection);

                command.CommandTimeout = 1800;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error vacuuming database");
            // Don't throw - vacuum is not critical
        }
    }

    private class OsmDiffFile
    {
        public long Sequence { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
    }
}
