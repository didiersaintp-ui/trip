namespace DataIngestor.Domain.Services;

/// <summary>
/// Common interface for all data source clients
/// </summary>
public interface IDataSourceClient
{
    /// <summary>
    /// Name of the data source
    /// </summary>
    string DataSourceName { get; }

    /// <summary>
    /// Checks if the client is healthy and can connect to the data source
    /// </summary>
    Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Health status of a data source
/// </summary>
public record DataSourceHealthStatus
{
    public bool IsHealthy { get; init; }
    public string? Message { get; init; }
    public DateTime CheckedAt { get; init; }
    public TimeSpan? ResponseTime { get; init; }
    public Dictionary<string, object>? Metadata { get; init; }
}
