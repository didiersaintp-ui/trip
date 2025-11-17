namespace DataIngestor.Domain.Services;

/// <summary>
/// Client for OpenWeatherMap API
/// Weather data for contextual travel suggestions
/// </summary>
public interface IMeteoClient : IDataSourceClient
{
    /// <summary>
    /// Get current weather for a location
    /// </summary>
    Task<CurrentWeather> GetCurrentWeatherAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get weather forecast (7 days)
    /// </summary>
    Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(
        double latitude,
        double longitude,
        int days = 7,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get weather alerts
    /// </summary>
    Task<IReadOnlyList<WeatherAlert>> GetAlertsAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Check if conditions are good for a specific transport mode
    /// </summary>
    Task<TransportConditionAdvice> GetTransportConditionAdviceAsync(
        double latitude,
        double longitude,
        string transportMode,
        CancellationToken cancellationToken = default);
}

public record CurrentWeather
{
    public required DateTime Timestamp { get; init; }
    public required double Temperature { get; init; } // Celsius
    public required double FeelsLike { get; init; }
    public required int Humidity { get; init; } // %
    public required double WindSpeed { get; init; } // m/s
    public int? WindDirection { get; init; } // degrees
    public required string Condition { get; init; } // Clear, Clouds, Rain, Snow, etc.
    public string? Description { get; init; }
    public int? Visibility { get; init; } // meters
    public double? RainVolume1h { get; init; } // mm
    public double? SnowVolume1h { get; init; } // mm
    public required int CloudCover { get; init; } // %
    public double? UvIndex { get; init; }
}

public record WeatherForecast
{
    public required DateTime DateTime { get; init; }
    public required double TempMin { get; init; }
    public required double TempMax { get; init; }
    public required string Condition { get; init; }
    public string? Description { get; init; }
    public int? PrecipitationProbability { get; init; } // %
    public double? PrecipitationVolume { get; init; } // mm
    public double? WindSpeed { get; init; }
    public int? WindDirection { get; init; }
    public int? Humidity { get; init; }
}

public record WeatherAlert
{
    public required string Event { get; init; }
    public required DateTime StartTime { get; init; }
    public required DateTime EndTime { get; init; }
    public required string Severity { get; init; } // Minor, Moderate, Severe, Extreme
    public required string Description { get; init; }
    public string? SenderName { get; init; }
}

public record TransportConditionAdvice
{
    public required string TransportMode { get; init; } // Walk, Bike, PublicTransport, Car
    public required bool IsRecommended { get; init; }
    public required string Advice { get; init; }
    public required string Reason { get; init; }
    public int? ComfortScore { get; init; } // 0-100
}
