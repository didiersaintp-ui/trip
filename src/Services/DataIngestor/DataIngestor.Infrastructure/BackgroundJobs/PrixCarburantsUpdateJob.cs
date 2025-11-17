using BuildingBlocks.Infrastructure.BackgroundJobs;
using BuildingBlocks.Infrastructure.Telemetry;
using Microsoft.Extensions.Logging;
using Npgsql;
using Quartz;
using System.Diagnostics;
using System.Xml.Linq;

namespace DataIngestor.Infrastructure.BackgroundJobs;

/// <summary>
/// Job for updating fuel prices (Prix des Carburants)
/// Features:
/// - Daily updates from data.gouv.fr
/// - Price change detection
/// - Historical price tracking
/// - Station status tracking
/// - Price variation analysis
/// </summary>
[DisallowConcurrentExecution]
public sealed class PrixCarburantsUpdateJob : BaseJob
{
    private readonly string _connectionString;
    private readonly ILogger<PrixCarburantsUpdateJob> _logger;

    private const string PrixCarburantsDataUrl = "https://donnees.roulez-eco.fr/opendata/instantane";

    public PrixCarburantsUpdateJob(
        string connectionString,
        ILogger<PrixCarburantsUpdateJob> logger,
        JobMetrics metrics,
        IDistributedLockService lockService)
        : base(logger, metrics, lockService)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _logger = logger;
    }

    protected override string JobName => "PrixCarburantsUpdate";

    protected override TimeSpan LockExpiryTime => TimeSpan.FromMinutes(30);

    protected override async Task<JobExecutionResult> ExecuteJobAsync(
        IJobExecutionContext context,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogInformation("Starting fuel prices update");

            // Step 1: Download XML data
            string downloadPath;
            using (ActivityHelper.StartActivity("DownloadFuelPricesData"))
            {
                _logger.LogInformation("Downloading fuel prices from {Url}", PrixCarburantsDataUrl);

                downloadPath = await DownloadFuelPricesDataAsync(cancellationToken);

                _logger.LogInformation("Downloaded fuel prices data to {Path}", downloadPath);
            }

            try
            {
                // Step 2: Parse XML data
                List<FuelStation> stations;
                using (ActivityHelper.StartActivity("ParseFuelPricesData"))
                {
                    _logger.LogInformation("Parsing fuel prices XML data");

                    stations = await ParseFuelPricesXmlAsync(downloadPath, cancellationToken);

                    _logger.LogInformation("Parsed {Count} fuel stations", stations.Count);
                }

                // Step 3: Calculate price variations
                var priceChanges = await CalculatePriceVariationsAsync(stations, cancellationToken);

                _logger.LogInformation(
                    "Price variations: Increased: {Increased}, Decreased: {Decreased}, Unchanged: {Unchanged}",
                    priceChanges.IncreasedCount,
                    priceChanges.DecreasedCount,
                    priceChanges.UnchangedCount);

                // Step 4: Update database
                using (ActivityHelper.StartActivity("UpdateFuelPricesDatabase"))
                {
                    await UpdateDatabaseAsync(stations, cancellationToken);
                }

                // Step 5: Store historical data
                using (ActivityHelper.StartActivity("StoreHistoricalPrices"))
                {
                    await StoreHistoricalPricesAsync(stations, cancellationToken);
                }

                stopwatch.Stop();

                _logger.LogInformation(
                    "Fuel prices update completed in {Duration}ms. Stations: {Stations}",
                    stopwatch.Elapsed.TotalMilliseconds,
                    stations.Count);

                var jobResult = JobExecutionResult.Successful(stations.Count, stations.Count);
                jobResult.Metadata["price_increases"] = priceChanges.IncreasedCount;
                jobResult.Metadata["price_decreases"] = priceChanges.DecreasedCount;
                jobResult.Metadata["avg_price_change"] = priceChanges.AveragePriceChange;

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
            _logger.LogError(ex, "Error in fuel prices update");
            return JobExecutionResult.Failed(ex.Message, ex);
        }
    }

    private async Task<string> DownloadFuelPricesDataAsync(CancellationToken cancellationToken)
    {
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromMinutes(5);

        var response = await httpClient.GetAsync(PrixCarburantsDataUrl, cancellationToken);
        response.EnsureSuccessStatusCode();

        var downloadPath = Path.Combine(
            Path.GetTempPath(),
            $"fuel_prices_{DateTime.UtcNow:yyyyMMddHHmmss}.xml");

        await using var fileStream = File.Create(downloadPath);
        await response.Content.CopyToAsync(fileStream, cancellationToken);

        return downloadPath;
    }

    private async Task<List<FuelStation>> ParseFuelPricesXmlAsync(
        string filePath,
        CancellationToken cancellationToken)
    {
        var stations = new List<FuelStation>();

        await using var stream = File.OpenRead(filePath);
        var doc = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);

        var pdvElements = doc.Descendants("pdv");

        foreach (var pdv in pdvElements)
        {
            try
            {
                var stationId = pdv.Attribute("id")?.Value;
                if (string.IsNullOrEmpty(stationId))
                {
                    continue;
                }

                var latitude = pdv.Attribute("latitude")?.Value;
                var longitude = pdv.Attribute("longitude")?.Value;

                var station = new FuelStation
                {
                    StationId = stationId,
                    Latitude = double.TryParse(latitude, out var lat) ? lat / 100000.0 : null,
                    Longitude = double.TryParse(longitude, out var lon) ? lon / 100000.0 : null,
                    Address = pdv.Element("adresse")?.Value,
                    City = pdv.Element("ville")?.Value,
                    PostalCode = pdv.Element("cp")?.Value,
                    Prices = new Dictionary<string, FuelPrice>()
                };

                var priceElements = pdv.Elements("prix");
                foreach (var priceElement in priceElements)
                {
                    var fuelType = priceElement.Attribute("nom")?.Value;
                    var priceValue = priceElement.Attribute("valeur")?.Value;
                    var updateDate = priceElement.Attribute("maj")?.Value;

                    if (!string.IsNullOrEmpty(fuelType) && !string.IsNullOrEmpty(priceValue))
                    {
                        if (double.TryParse(priceValue, out var price) &&
                            DateTime.TryParse(updateDate, out var updated))
                        {
                            station.Prices[fuelType] = new FuelPrice
                            {
                                Value = price / 1000.0, // Price in euros
                                UpdatedAt = updated
                            };
                        }
                    }
                }

                stations.Add(station);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Error parsing fuel station");
            }
        }

        return stations;
    }

    private async Task<PriceChangeSummary> CalculatePriceVariationsAsync(
        List<FuelStation> stations,
        CancellationToken cancellationToken)
    {
        var summary = new PriceChangeSummary();
        var priceChanges = new List<double>();

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var station in stations)
        {
            foreach (var (fuelType, currentPrice) in station.Prices)
            {
                await using var command = new NpgsqlCommand(
                    @"SELECT price
                      FROM fuel_prices
                      WHERE station_id = @station_id
                        AND fuel_type = @fuel_type
                      ORDER BY updated_at DESC
                      LIMIT 1",
                    connection);

                command.Parameters.AddWithValue("station_id", station.StationId);
                command.Parameters.AddWithValue("fuel_type", fuelType);

                var previousPrice = await command.ExecuteScalarAsync(cancellationToken);

                if (previousPrice != null && previousPrice != DBNull.Value)
                {
                    var previousValue = Convert.ToDouble(previousPrice);
                    var change = currentPrice.Value - previousValue;

                    if (Math.Abs(change) > 0.001) // More than 0.1 cent
                    {
                        priceChanges.Add(change);

                        if (change > 0)
                        {
                            summary.IncreasedCount++;
                        }
                        else
                        {
                            summary.DecreasedCount++;
                        }
                    }
                    else
                    {
                        summary.UnchangedCount++;
                    }
                }
            }
        }

        if (priceChanges.Count > 0)
        {
            summary.AveragePriceChange = priceChanges.Average();
        }

        return summary;
    }

    private async Task UpdateDatabaseAsync(
        List<FuelStation> stations,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            foreach (var station in stations)
            {
                // Upsert fuel station
                await using var stationCommand = new NpgsqlCommand(
                    @"INSERT INTO fuel_stations
                      (station_id, latitude, longitude, address, city, postal_code, location, updated_at)
                      VALUES (@id, @lat, @lon, @address, @city, @postal_code, ST_SetSRID(ST_MakePoint(@lon, @lat), 4326), NOW())
                      ON CONFLICT (station_id) DO UPDATE
                      SET latitude = @lat,
                          longitude = @lon,
                          address = @address,
                          city = @city,
                          postal_code = @postal_code,
                          location = ST_SetSRID(ST_MakePoint(@lon, @lat), 4326),
                          updated_at = NOW()",
                    connection,
                    transaction);

                stationCommand.Parameters.AddWithValue("id", station.StationId);
                stationCommand.Parameters.AddWithValue("lat", (object?)station.Latitude ?? DBNull.Value);
                stationCommand.Parameters.AddWithValue("lon", (object?)station.Longitude ?? DBNull.Value);
                stationCommand.Parameters.AddWithValue("address", (object?)station.Address ?? DBNull.Value);
                stationCommand.Parameters.AddWithValue("city", (object?)station.City ?? DBNull.Value);
                stationCommand.Parameters.AddWithValue("postal_code", (object?)station.PostalCode ?? DBNull.Value);

                await stationCommand.ExecuteNonQueryAsync(cancellationToken);

                // Update current prices
                foreach (var (fuelType, price) in station.Prices)
                {
                    await using var priceCommand = new NpgsqlCommand(
                        @"INSERT INTO fuel_prices
                          (station_id, fuel_type, price, updated_at)
                          VALUES (@station_id, @fuel_type, @price, @updated_at)
                          ON CONFLICT (station_id, fuel_type) DO UPDATE
                          SET price = @price,
                              updated_at = @updated_at",
                        connection,
                        transaction);

                    priceCommand.Parameters.AddWithValue("station_id", station.StationId);
                    priceCommand.Parameters.AddWithValue("fuel_type", fuelType);
                    priceCommand.Parameters.AddWithValue("price", price.Value);
                    priceCommand.Parameters.AddWithValue("updated_at", price.UpdatedAt);

                    await priceCommand.ExecuteNonQueryAsync(cancellationToken);
                }
            }

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("Updated {Count} fuel stations", stations.Count);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Error updating database, rolling back");
            throw;
        }
    }

    private async Task StoreHistoricalPricesAsync(
        List<FuelStation> stations,
        CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var recordsStored = 0;

        foreach (var station in stations)
        {
            foreach (var (fuelType, price) in station.Prices)
            {
                await using var command = new NpgsqlCommand(
                    @"INSERT INTO fuel_price_history
                      (station_id, fuel_type, price, recorded_at)
                      VALUES (@station_id, @fuel_type, @price, NOW())
                      ON CONFLICT DO NOTHING",
                    connection);

                command.Parameters.AddWithValue("station_id", station.StationId);
                command.Parameters.AddWithValue("fuel_type", fuelType);
                command.Parameters.AddWithValue("price", price.Value);

                var rows = await command.ExecuteNonQueryAsync(cancellationToken);
                recordsStored += rows;
            }
        }

        _logger.LogInformation("Stored {Count} historical price records", recordsStored);
    }

    private class FuelStation
    {
        public string StationId { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public Dictionary<string, FuelPrice> Prices { get; set; } = new();
    }

    private class FuelPrice
    {
        public double Value { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    private class PriceChangeSummary
    {
        public int IncreasedCount { get; set; }
        public int DecreasedCount { get; set; }
        public int UnchangedCount { get; set; }
        public double AveragePriceChange { get; set; }
    }
}
