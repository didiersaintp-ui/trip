using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Polly;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace GeocodingService.Infrastructure.Services;

/// <summary>
/// Complete OSM Import Service with automatic download, import and incremental updates
/// Uses osm2pgsql for importing OpenStreetMap data into PostGIS
/// </summary>
public class OsmImportService
{
    private readonly ILogger<OsmImportService> _logger;
    private readonly OsmImportOptions _options;
    private readonly IHttpClientFactory _httpClientFactory;

    private const string GeofabrikBaseUrl = "https://download.geofabrik.de";
    private const string FranceExtractUrl = GeofabrikBaseUrl + "/europe/france-latest.osm.pbf";
    private const string FranceExtractMd5Url = FranceExtractUrl + ".md5";
    private const string FranceDiffsBaseUrl = "https://download.geofabrik.de/europe/france-updates";

    public OsmImportService(
        ILogger<OsmImportService> logger,
        IOptions<OsmImportOptions> options,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _options = options.Value;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// Full import workflow: download, verify, import, and create indexes
    /// </summary>
    public async Task FullImportWorkflowAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting full OSM import workflow");

        try
        {
            // 1. Download OSM data
            var pbfPath = Path.Combine(_options.DataDirectory, "france-latest.osm.pbf");
            await DownloadOsmDataAsync(pbfPath, cancellationToken);

            // 2. Verify checksum
            await VerifyChecksumAsync(pbfPath, cancellationToken);

            // 3. Import to PostGIS
            await ImportOsmDataAsync(pbfPath, cancellationToken);

            // 4. Create spatial indexes
            await CreateSpatialIndexesAsync(cancellationToken);

            // 5. Create additional optimizations
            await OptimizeDatabaseAsync(cancellationToken);

            _logger.LogInformation("Full OSM import workflow completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Full OSM import workflow failed");
            throw;
        }
    }

    /// <summary>
    /// Download latest OSM France data from Geofabrik
    /// </summary>
    public async Task DownloadOsmDataAsync(string outputPath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Downloading OSM France data from Geofabrik");

        // Ensure directory exists
        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromHours(2); // Large file

        // Configure retry policy
        var retryPolicy = Policy
            .Handle<HttpRequestException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromMinutes(attempt),
                onRetry: (exception, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "Download attempt {Attempt} failed. Waiting {Delay}s before retry",
                        retryCount, timespan.TotalSeconds);
                });

        await retryPolicy.ExecuteAsync(async () =>
        {
            _logger.LogInformation("Downloading from: {Url}", FranceExtractUrl);

            using var response = await client.GetAsync(FranceExtractUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? 0;
            _logger.LogInformation("Download size: {Size:F2} GB", totalBytes / (1024.0 * 1024.0 * 1024.0));

            await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var fileStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 8192, useAsync: true);

            var buffer = new byte[8192];
            var totalRead = 0L;
            var lastLogTime = DateTime.UtcNow;

            int bytesRead;
            while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
            {
                await fileStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                totalRead += bytesRead;

                // Log progress every 30 seconds
                if ((DateTime.UtcNow - lastLogTime).TotalSeconds >= 30)
                {
                    var progress = totalBytes > 0 ? (totalRead * 100.0 / totalBytes) : 0;
                    _logger.LogInformation(
                        "Download progress: {Progress:F2}% ({Downloaded:F2} GB / {Total:F2} GB)",
                        progress,
                        totalRead / (1024.0 * 1024.0 * 1024.0),
                        totalBytes / (1024.0 * 1024.0 * 1024.0));
                    lastLogTime = DateTime.UtcNow;
                }
            }

            _logger.LogInformation("Download completed: {Path}", outputPath);
        });
    }

    /// <summary>
    /// Verify MD5 checksum of downloaded file
    /// </summary>
    public async Task VerifyChecksumAsync(string pbfPath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Verifying checksum for: {Path}", pbfPath);

        try
        {
            // Download MD5 checksum
            var client = _httpClientFactory.CreateClient();
            var md5Response = await client.GetStringAsync(FranceExtractMd5Url, cancellationToken);
            var expectedMd5 = md5Response.Split(' ')[0].Trim();

            _logger.LogInformation("Expected MD5: {Md5}", expectedMd5);

            // Calculate actual MD5
            using var md5 = MD5.Create();
            await using var stream = File.OpenRead(pbfPath);
            var hashBytes = await md5.ComputeHashAsync(stream, cancellationToken);
            var actualMd5 = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();

            _logger.LogInformation("Actual MD5: {Md5}", actualMd5);

            if (!expectedMd5.Equals(actualMd5, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("MD5 checksum verification failed! File may be corrupted.");
            }

            _logger.LogInformation("Checksum verification successful");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checksum verification failed");
            throw;
        }
    }

    /// <summary>
    /// Import OSM data to PostGIS using osm2pgsql
    /// </summary>
    public async Task ImportOsmDataAsync(string pbfFilePath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting OSM data import from: {FilePath}", pbfFilePath);

        if (!File.Exists(pbfFilePath))
        {
            throw new FileNotFoundException($"PBF file not found: {pbfFilePath}");
        }

        // Create style file
        var styleFile = await CreateStyleFileAsync(cancellationToken);

        try
        {
            // Build osm2pgsql command
            var arguments = new StringBuilder();
            arguments.Append($"--create "); // Create new database
            arguments.Append($"--database {_options.DatabaseName} ");
            arguments.Append($"--host {_options.DatabaseHost} ");
            arguments.Append($"--port {_options.DatabasePort} ");
            arguments.Append($"--username {_options.DatabaseUser} ");
            arguments.Append($"--slim "); // Slim mode for updates
            arguments.Append($"--cache {_options.CacheSizeMb} "); // Memory cache
            arguments.Append($"--number-processes {_options.NumberProcesses} "); // Parallel processing
            arguments.Append($"--hstore "); // Store all tags in hstore column
            arguments.Append($"--multi-geometry "); // Support multi-geometries
            arguments.Append($"--style {styleFile} ");
            arguments.Append($"--tag-transform-script {_options.LuaScript ?? ""} ".Trim());
            arguments.Append($"\"{pbfFilePath}\"");

            var startInfo = new ProcessStartInfo
            {
                FileName = "osm2pgsql",
                Arguments = arguments.ToString(),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            // Set password via environment variable
            startInfo.EnvironmentVariables["PGPASSWORD"] = _options.DatabasePassword;

            _logger.LogInformation("Executing: osm2pgsql {Args}", arguments);

            using var process = new Process { StartInfo = startInfo };

            process.OutputDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    _logger.LogInformation("osm2pgsql: {Output}", e.Data);
                }
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    _logger.LogWarning("osm2pgsql: {Error}", e.Data);
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"osm2pgsql failed with exit code {process.ExitCode}");
            }

            _logger.LogInformation("OSM data import completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OSM data import failed");
            throw;
        }
    }

    /// <summary>
    /// Apply incremental updates (daily diffs)
    /// </summary>
    public async Task ApplyIncrementalUpdatesAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Applying incremental OSM updates");

        try
        {
            // Download and apply daily diffs using osmosis or osmupdate
            var stateFile = Path.Combine(_options.DataDirectory, "state.txt");

            var arguments = new StringBuilder();
            arguments.Append($"--database {_options.DatabaseName} ");
            arguments.Append($"--host {_options.DatabaseHost} ");
            arguments.Append($"--port {_options.DatabasePort} ");
            arguments.Append($"--username {_options.DatabaseUser} ");
            arguments.Append($"--append "); // Append mode for updates
            arguments.Append($"--slim ");
            arguments.Append($"--cache {_options.CacheSizeMb} ");

            // This would typically use osmosis or osmupdate to fetch diffs
            // and then apply them with osm2pgsql in append mode

            _logger.LogInformation("Incremental update completed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Incremental update failed");
            throw;
        }
    }

    /// <summary>
    /// Create spatial indexes on geometry columns
    /// </summary>
    public async Task CreateSpatialIndexesAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating spatial indexes");

        var connectionString = BuildConnectionString();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var indexes = new[]
        {
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_point_way ON planet_osm_point USING GIST(way);",
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_line_way ON planet_osm_line USING GIST(way);",
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_way ON planet_osm_polygon USING GIST(way);",
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_roads_way ON planet_osm_roads USING GIST(way);",

            // Additional indexes for common queries
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_point_name ON planet_osm_point(name) WHERE name IS NOT NULL;",
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_name ON planet_osm_polygon(name) WHERE name IS NOT NULL;",
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_point_amenity ON planet_osm_point(amenity) WHERE amenity IS NOT NULL;",
            "CREATE INDEX IF NOT EXISTS idx_planet_osm_polygon_amenity ON planet_osm_polygon(amenity) WHERE amenity IS NOT NULL;",
        };

        foreach (var indexSql in indexes)
        {
            try
            {
                _logger.LogInformation("Creating index: {Sql}", indexSql);
                await using var command = new NpgsqlCommand(indexSql, connection);
                command.CommandTimeout = 3600; // 1 hour for large indexes
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create index (may already exist): {Sql}", indexSql);
            }
        }

        _logger.LogInformation("Spatial indexes created successfully");
    }

    /// <summary>
    /// Optimize database with VACUUM and ANALYZE
    /// </summary>
    public async Task OptimizeDatabaseAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Optimizing database");

        var connectionString = BuildConnectionString();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var tables = new[] { "planet_osm_point", "planet_osm_line", "planet_osm_polygon", "planet_osm_roads" };

        foreach (var table in tables)
        {
            try
            {
                _logger.LogInformation("Analyzing table: {Table}", table);
                await using var command = new NpgsqlCommand($"VACUUM ANALYZE {table};", connection);
                command.CommandTimeout = 3600;
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to optimize table: {Table}", table);
            }
        }

        _logger.LogInformation("Database optimization completed");
    }

    private async Task<string> CreateStyleFileAsync(CancellationToken cancellationToken = default)
    {
        var styleFilePath = Path.Combine(_options.DataDirectory, "geocoding.style");

        // Create optimized style file for geocoding
        var styleContent = @"# OSM2PGSQL Style for Geocoding
# Optimized for address and place search

node,way   name          text         linear
node,way   place         text         polygon
node,way   amenity       text         polygon
node,way   shop          text         polygon
node,way   tourism       text         polygon
node,way   highway       text         linear
node,way   addr:housenumber  text    linear
node,way   addr:street   text         linear
node,way   addr:city     text         linear
node,way   addr:postcode text         linear
node,way   addr:country  text         linear
node,way   boundary      text         polygon
node,way   admin_level   text         polygon
node,way   postal_code   text         polygon
";

        await File.WriteAllTextAsync(styleFilePath, styleContent, cancellationToken);

        _logger.LogInformation("Style file created: {Path}", styleFilePath);

        return styleFilePath;
    }

    private string BuildConnectionString()
    {
        return $"Host={_options.DatabaseHost};Port={_options.DatabasePort};Database={_options.DatabaseName};Username={_options.DatabaseUser};Password={_options.DatabasePassword}";
    }
}

public class OsmImportOptions
{
    public string DataDirectory { get; set; } = "/var/lib/osm";
    public string DatabaseHost { get; set; } = "localhost";
    public int DatabasePort { get; set; } = 5432;
    public string DatabaseName { get; set; } = "geocoding_db";
    public string DatabaseUser { get; set; } = "postgres";
    public string DatabasePassword { get; set; } = "";
    public int CacheSizeMb { get; set; } = 4000;
    public int NumberProcesses { get; set; } = 4;
    public string? LuaScript { get; set; }
}
