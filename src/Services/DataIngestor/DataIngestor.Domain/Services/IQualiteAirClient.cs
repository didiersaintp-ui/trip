namespace DataIngestor.Domain.Services;

/// <summary>
/// Client for air quality data (PREV'AIR or regional AASQA)
/// </summary>
public interface IQualiteAirClient : IDataSourceClient
{
    /// <summary>
    /// Get current air quality for a location
    /// </summary>
    Task<AirQuality> GetCurrentAirQualityAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get air quality forecast
    /// </summary>
    Task<IReadOnlyList<AirQualityForecast>> GetForecastAsync(
        double latitude,
        double longitude,
        int days = 3,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get pollution alerts
    /// </summary>
    Task<IReadOnlyList<PollutionAlert>> GetAlertsAsync(
        string? region = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get air quality by city
    /// </summary>
    Task<AirQuality> GetAirQualityByCityAsync(
        string cityName,
        CancellationToken cancellationToken = default);
}

public record AirQuality
{
    public required DateTime Timestamp { get; init; }
    public required int AirQualityIndex { get; init; } // 0-500 (US EPA standard)
    public required string QualityLevel { get; init; } // Good, Moderate, Unhealthy for Sensitive Groups, Unhealthy, Very Unhealthy, Hazardous
    public required string MainPollutant { get; init; } // PM2.5, PM10, O3, NO2, SO2, CO
    public Dictionary<string, PollutantMeasurement> Pollutants { get; init; } = new();
    public string? HealthRecommendations { get; init; }
}

public record PollutantMeasurement
{
    public required string Pollutant { get; init; }
    public required double Concentration { get; init; } // µg/m³ or ppm depending on pollutant
    public required string Unit { get; init; }
    public required int SubIndex { get; init; }
}

public record AirQualityForecast
{
    public required DateTime Date { get; init; }
    public required int AirQualityIndex { get; init; }
    public required string QualityLevel { get; init; }
    public required string MainPollutant { get; init; }
}

public record PollutionAlert
{
    public required string Id { get; init; }
    public required string Region { get; init; }
    public required string Level { get; init; } // Information, Alert, Critical
    public required string Pollutant { get; init; }
    public required DateTime StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public required string Description { get; init; }
    public IReadOnlyList<string> Recommendations { get; init; } = Array.Empty<string>();
}
