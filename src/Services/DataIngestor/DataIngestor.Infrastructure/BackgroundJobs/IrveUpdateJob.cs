using BuildingBlocks.Infrastructure.BackgroundJobs;
using BuildingBlocks.Infrastructure.Telemetry;
using Microsoft.Extensions.Logging;
using Npgsql;
using Quartz;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataIngestor.Infrastructure.BackgroundJobs;

/// <summary>
/// Job for updating IRVE (Infrastructure de Recharge de Véhicules Électriques) data
/// Electric vehicle charging station information
/// Features:
/// - Daily updates from data.gouv.fr
/// - Detection of new stations
/// - Status updates (available, in service, out of service)
/// - Geographic indexing
/// - Change tracking
/// </summary>
[DisallowConcurrentExecution]
public sealed class IrveUpdateJob : BaseJob
{
    private readonly string _connectionString;
    private readonly ILogger<IrveUpdateJob> _logger;

    private const string IrveDataUrl = "https://www.data.gouv.fr/fr/datasets/r/c1eae4a5-aa69-4a42-91d0-33a1d69d95f7"; // Consolidated IRVE data

    public IrveUpdateJob(
        string connectionString,
        ILogger<IrveUpdateJob> logger,
        JobMetrics metrics,
        IDistributedLockService lockService)
        : base(logger, metrics, lockService)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _logger = logger;
    }

    protected override string JobName => "IrveUpdate";

    protected override TimeSpan LockExpiryTime => TimeSpan.FromMinutes(30);

    protected override async Task<JobExecutionResult> ExecuteJobAsync(
        IJobExecutionContext context,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("Starting IRVE data update");

            // Step 1: Download IRVE data
            string downloadPath;
            using (ActivityHelper.StartActivity("DownloadIrveData"))
            {
                _logger.LogInformation("Downloading IRVE data from {Url}", IrveDataUrl);

                downloadPath = await DownloadIrveDataAsync(cancellationToken);

                _logger.LogInformation("Downloaded IRVE data to {Path}", downloadPath);
            }

            try
            {
                // Step 2: Parse CSV data
                List<IrveStation> stations;
                using (ActivityHelper.StartActivity("ParseIrveData"))
                {
                    _logger.LogInformation("Parsing IRVE data");

                    stations = await ParseIrveCsvAsync(downloadPath, cancellationToken);

                    _logger.LogInformation("Parsed {Count} IRVE stations", stations.Count);
                }

                // Step 3: Compare with existing data
                var (newStations, updatedStations, unchangedCount) = await CompareWithExistingDataAsync(
                    stations,
                    cancellationToken);

                _logger.LogInformation(
                    "IRVE comparison: New: {New}, Updated: {Updated}, Unchanged: {Unchanged}",
                    newStations.Count,
                    updatedStations.Count,
                    unchangedCount);

                // Step 4: Update database
                using (ActivityHelper.StartActivity("UpdateIrveDatabase"))
                {
                    await UpdateDatabaseAsync(newStations, updatedStations, cancellationToken);
                }

                // Step 5: Rebuild spatial indexes if many changes
                if (newStations.Count + updatedStations.Count > 100)
                {
                    using (ActivityHelper.StartActivity("RebuildSpatialIndexes"))
                    {
                        await RebuildSpatialIndexesAsync(cancellationToken);
                    }
                }

                stopwatch.Stop();

                _logger.LogInformation(
                    "IRVE update completed in {Duration}ms. " +
                    "New: {New}, Updated: {Updated}, Total: {Total}",
                    stopwatch.Elapsed.TotalMilliseconds,
                    newStations.Count,
                    updatedStations.Count,
                    stations.Count);

                var jobResult = JobExecutionResult.Successful(stations.Count, newStations.Count + updatedStations.Count);
                jobResult.Metadata["new_stations"] = newStations.Count;
                jobResult.Metadata["updated_stations"] = updatedStations.Count;
                jobResult.Metadata["unchanged_stations"] = unchangedCount;

                return jobResult;
            }
            finally
            {
                // Cleanup
                if (File.Exists(downloadPath))
                {
                    File.Delete(downloadPath);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in IRVE update");
            return JobExecutionResult.Failed(ex.Message, ex);
        }
    }

    private async Task<string> DownloadIrveDataAsync(CancellationToken cancellationToken)
    {
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromMinutes(5);

        var response = await httpClient.GetAsync(IrveDataUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var downloadPath = Path.Combine(
            Path.GetTempPath(),
            $"irve_data_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");

        await using var fileStream = File.Create(downloadPath);
        await response.Content.CopyToAsync(fileStream, cancellationToken);

        return downloadPath;
    }

    private async Task<List<IrveStation>> ParseIrveCsvAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        var stations = new List<IrveStation>();

        using var reader = new StreamReader(filePath);

        // Read header
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrEmpty(headerLine))
        {
            throw new InvalidOperationException("CSV file has no header");
        }

        var headers = headerLine.Split(';');
        var idIndex = Array.IndexOf(headers, "id_pdc_itinerance");
        var nameIndex = Array.IndexOf(headers, "nom_station");
        var addressIndex = Array.IndexOf(headers, "adresse_station");
        var latIndex = Array.IndexOf(headers, "coordonneesXY");
        var statusIndex = Array.IndexOf(headers, "statut_pdc");
        var powerIndex = Array.IndexOf(headers, "puissance_nominale");

        var lineNumber = 1;

        while (!reader.EndOfStream)
        {
            lineNumber++;
            var line = await reader.ReadLineAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var fields = line.Split(';');

                if (fields.Length < headers.Length)
                {
                    _logger.LogWarning("Line {LineNumber}: Invalid field count", lineNumber);
                    continue;
                }

                // Parse coordinates (format: "[lat, lon]" or "lat,lon")
                double? latitude = null;
                double? longitude = null;

                if (latIndex >= 0 && !string.IsNullOrEmpty(fields[latIndex]))
                {
                    var coords = fields[latIndex].Trim('[', ']', '"').Split(',');
                    if (coords.Length == 2)
                    {
                        if (double.TryParse(coords[0].Trim(), out var lat) &&
                            double.TryParse(coords[1].Trim(), out var lon))
                        {
                            latitude = lat;
                            longitude = lon;
                        }
                    }
                }

                var station = new IrveStation
                {
                    Id = idIndex >= 0 ? fields[idIndex].Trim('"') : string.Empty,
                    Name = nameIndex >= 0 ? fields[nameIndex].Trim('"') : string.Empty,
                    Address = addressIndex >= 0 ? fields[addressIndex].Trim('"') : string.Empty,
                    Latitude = latitude,
                    Longitude = longitude,
                    Status = statusIndex >= 0 ? fields[statusIndex].Trim('"') : string.Empty,
                    Power = powerIndex >= 0 && double.TryParse(fields[powerIndex], out var p) ? p : null
                };

                if (string.IsNullOrEmpty(station.Id))
                {
                    _logger.LogWarning("Line {LineNumber}: Missing station ID", lineNumber);
                    continue;
                }

                stations.Add(station);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Error parsing line {LineNumber}",
                    lineNumber);
            }
        }

        return stations;
    }

    private async Task<(List<IrveStation> NewStations, List<IrveStation> UpdatedStations, int UnchangedCount)>
        CompareWithExistingDataAsync(
            List<IrveStation> stations,
            CancellationToken cancellationToken)
    {
        var newStations = new List<IrveStation>();
        var updatedStations = new List<IrveStation>();
        var unchangedCount = 0;

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var station in stations)
        {
            await using var command = new NpgsqlCommand(
                @"SELECT status, power, latitude, longitude, updated_at
                  FROM irve_stations
                  WHERE station_id = @id",
                connection);

            command.Parameters.AddWithValue("id", station.Id);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            if (await reader.ReadAsync(cancellationToken))
            {
                // Existing station - check if updated
                var existingStatus = reader.GetString(0);
                var existingPower = reader.IsDBNull(1) ? (double?)null : reader.GetDouble(1);
                var existingLat = reader.IsDBNull(2) ? (double?)null : reader.GetDouble(2);
                var existingLon = reader.IsDBNull(3) ? (double?)null : reader.GetDouble(3);

                var hasChanges =
                    station.Status != existingStatus ||
                    station.Power != existingPower ||
                    station.Latitude != existingLat ||
                    station.Longitude != existingLon;

                if (hasChanges)
                {
                    updatedStations.Add(station);
                }
                else
                {
                    unchangedCount++;
                }
            }
            else
            {
                // New station
                newStations.Add(station);
            }
        }

        return (newStations, updatedStations, unchangedCount);
    }

    private async Task UpdateDatabaseAsync(
        List<IrveStation> newStations,
        List<IrveStation> updatedStations,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            // Insert new stations
            foreach (var station in newStations)
            {
                await using var command = new NpgsqlCommand(
                    @"INSERT INTO irve_stations
                      (station_id, name, address, latitude, longitude, status, power, location, created_at, updated_at)
                      VALUES (@id, @name, @address, @lat, @lon, @status, @power, ST_SetSRID(ST_MakePoint(@lon, @lat), 4326), NOW(), NOW())",
                    connection,
                    transaction);

                command.Parameters.AddWithValue("id", station.Id);
                command.Parameters.AddWithValue("name", station.Name);
                command.Parameters.AddWithValue("address", (object?)station.Address ?? DBNull.Value);
                command.Parameters.AddWithValue("lat", (object?)station.Latitude ?? DBNull.Value);
                command.Parameters.AddWithValue("lon", (object?)station.Longitude ?? DBNull.Value);
                command.Parameters.AddWithValue("status", (object?)station.Status ?? DBNull.Value);
                command.Parameters.AddWithValue("power", (object?)station.Power ?? DBNull.Value);

                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            // Update existing stations
            foreach (var station in updatedStations)
            {
                await using var command = new NpgsqlCommand(
                    @"UPDATE irve_stations
                      SET name = @name,
                          address = @address,
                          latitude = @lat,
                          longitude = @lon,
                          status = @status,
                          power = @power,
                          location = ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),
                          updated_at = NOW()
                      WHERE station_id = @id",
                    connection,
                    transaction);

                command.Parameters.AddWithValue("id", station.Id);
                command.Parameters.AddWithValue("name", station.Name);
                command.Parameters.AddWithValue("address", (object?)station.Address ?? DBNull.Value);
                command.Parameters.AddWithValue("lat", (object?)station.Latitude ?? DBNull.Value);
                command.Parameters.AddWithValue("lon", (object?)station.Longitude ?? DBNull.Value);
                command.Parameters.AddWithValue("status", (object?)station.Status ?? DBNull.Value);
                command.Parameters.AddWithValue("power", (object?)station.Power ?? DBNull.Value);

                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Database updated. Inserted: {New}, Updated: {Updated}",
                newStations.Count,
                updatedStations.Count);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Error updating database, rolling back");
            throw;
        }
    }

    private async Task RebuildSpatialIndexesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new NpgsqlCommand(
                "REINDEX INDEX irve_stations_location_idx;",
                connection);

            command.CommandTimeout = 300; // 5 minutes
            await command.ExecuteNonQueryAsync(cancellationToken);

            _logger.LogInformation("Rebuilt IRVE spatial indexes");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error rebuilding spatial indexes");
            // Don't throw - index rebuild is not critical
        }
    }

    private class IrveStation
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Status { get; set; }
        public double? Power { get; set; }
    }
}
