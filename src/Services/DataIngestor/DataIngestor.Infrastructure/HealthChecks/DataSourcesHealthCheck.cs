using DataIngestor.Domain.Services;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace DataIngestor.Infrastructure.HealthChecks;

/// <summary>
/// Comprehensive health check for all data source clients
/// </summary>
public class DataSourcesHealthCheck : IHealthCheck
{
    private readonly ILogger<DataSourcesHealthCheck> _logger;
    private readonly ITransportDataGouvClient? _transportDataGouvClient;
    private readonly ISncfApiClient? _sncfApiClient;
    private readonly IIrveClient? _irveClient;
    private readonly IPrixCarburantsClient? _prixCarburantsClient;
    private readonly IMeteoClient? _meteoClient;
    private readonly IQualiteAirClient? _qualiteAirClient;

    public DataSourcesHealthCheck(
        ILogger<DataSourcesHealthCheck> logger,
        ITransportDataGouvClient? transportDataGouvClient = null,
        ISncfApiClient? sncfApiClient = null,
        IIrveClient? irveClient = null,
        IPrixCarburantsClient? prixCarburantsClient = null,
        IMeteoClient? meteoClient = null,
        IQualiteAirClient? qualiteAirClient = null)
    {
        _logger = logger;
        _transportDataGouvClient = transportDataGouvClient;
        _sncfApiClient = sncfApiClient;
        _irveClient = irveClient;
        _prixCarburantsClient = prixCarburantsClient;
        _meteoClient = meteoClient;
        _qualiteAirClient = qualiteAirClient;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Checking health of all data sources");

        var results = new Dictionary<string, object>();
        var unhealthySources = new List<string>();
        var degradedSources = new List<string>();

        // Check TransportDataGouv
        if (_transportDataGouvClient != null)
        {
            var health = await CheckSourceAsync(
                _transportDataGouvClient,
                "TransportDataGouv",
                cancellationToken);
            results[_transportDataGouvClient.DataSourceName] = health;

            if (!health.IsHealthy)
                unhealthySources.Add(_transportDataGouvClient.DataSourceName);
        }

        // Check SNCF API
        if (_sncfApiClient != null)
        {
            var health = await CheckSourceAsync(
                _sncfApiClient,
                "SNCF API",
                cancellationToken);
            results[_sncfApiClient.DataSourceName] = health;

            if (!health.IsHealthy)
                unhealthySources.Add(_sncfApiClient.DataSourceName);
        }

        // Check IRVE
        if (_irveClient != null)
        {
            var health = await CheckSourceAsync(
                _irveClient,
                "IRVE",
                cancellationToken);
            results[_irveClient.DataSourceName] = health;

            if (!health.IsHealthy)
                degradedSources.Add(_irveClient.DataSourceName); // Non-critical
        }

        // Check Prix Carburants
        if (_prixCarburantsClient != null)
        {
            var health = await CheckSourceAsync(
                _prixCarburantsClient,
                "Prix Carburants",
                cancellationToken);
            results[_prixCarburantsClient.DataSourceName] = health;

            if (!health.IsHealthy)
                degradedSources.Add(_prixCarburantsClient.DataSourceName); // Non-critical
        }

        // Check Meteo
        if (_meteoClient != null)
        {
            var health = await CheckSourceAsync(
                _meteoClient,
                "Weather",
                cancellationToken);
            results[_meteoClient.DataSourceName] = health;

            if (!health.IsHealthy)
                degradedSources.Add(_meteoClient.DataSourceName); // Non-critical
        }

        // Check Air Quality
        if (_qualiteAirClient != null)
        {
            var health = await CheckSourceAsync(
                _qualiteAirClient,
                "Air Quality",
                cancellationToken);
            results[_qualiteAirClient.DataSourceName] = health;

            if (!health.IsHealthy)
                degradedSources.Add(_qualiteAirClient.DataSourceName); // Non-critical
        }

        // Determine overall health status
        if (unhealthySources.Any())
        {
            var message = $"Critical data sources unavailable: {string.Join(", ", unhealthySources)}";
            _logger.LogError(message);
            return HealthCheckResult.Unhealthy(message, data: results);
        }

        if (degradedSources.Any())
        {
            var message = $"Some data sources unavailable: {string.Join(", ", degradedSources)}";
            _logger.LogWarning(message);
            return HealthCheckResult.Degraded(message, data: results);
        }

        _logger.LogInformation("All data sources are healthy");
        return HealthCheckResult.Healthy("All data sources are operational", data: results);
    }

    private async Task<DataSourceHealthStatus> CheckSourceAsync(
        IDataSourceClient client,
        string sourceName,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Checking health of {Source}", sourceName);
            var status = await client.CheckHealthAsync(cancellationToken);
            _logger.LogDebug(
                "{Source} health: {IsHealthy} - {Message}",
                sourceName,
                status.IsHealthy,
                status.Message);
            return status;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking health of {Source}", sourceName);
            return new DataSourceHealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow
            };
        }
    }
}
