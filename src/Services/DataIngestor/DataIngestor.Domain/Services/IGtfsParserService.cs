using DataIngestor.Domain.Entities;

namespace DataIngestor.Domain.Services;

/// <summary>
/// Service interface for parsing GTFS feeds
/// </summary>
public interface IGtfsParserService
{
    /// <summary>
    /// Parses a GTFS feed from a file path
    /// </summary>
    /// <param name="feedId">ID of the GTFS feed</param>
    /// <param name="filePath">Path to the GTFS zip file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Parsed network with all transit data</returns>
    Task<Network> ParseAsync(Guid feedId, string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a GTFS feed file
    /// </summary>
    /// <param name="filePath">Path to the GTFS zip file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if valid, false otherwise</returns>
    Task<bool> ValidateAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets validation errors from a GTFS feed file
    /// </summary>
    /// <param name="filePath">Path to the GTFS zip file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of validation errors</returns>
    Task<IReadOnlyList<string>> GetValidationErrorsAsync(string filePath, CancellationToken cancellationToken = default);
}
