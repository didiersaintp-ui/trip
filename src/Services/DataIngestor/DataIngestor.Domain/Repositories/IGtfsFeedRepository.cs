using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Enums;

namespace DataIngestor.Domain.Repositories;

/// <summary>
/// Repository interface for GTFS feeds
/// </summary>
public interface IGtfsFeedRepository
{
    /// <summary>
    /// Gets a GTFS feed by ID
    /// </summary>
    Task<GtfsFeed?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a GTFS feed by external ID
    /// </summary>
    Task<GtfsFeed?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all GTFS feeds
    /// </summary>
    Task<IReadOnlyList<GtfsFeed>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets GTFS feeds by status
    /// </summary>
    Task<IReadOnlyList<GtfsFeed>> GetByStatusAsync(FeedStatus status, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets GTFS feeds with auto-sync enabled
    /// </summary>
    Task<IReadOnlyList<GtfsFeed>> GetAutoSyncEnabledAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets GTFS feeds by country code
    /// </summary>
    Task<IReadOnlyList<GtfsFeed>> GetByCountryCodeAsync(string countryCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new GTFS feed
    /// </summary>
    Task<GtfsFeed> AddAsync(GtfsFeed feed, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing GTFS feed
    /// </summary>
    Task UpdateAsync(GtfsFeed feed, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a GTFS feed
    /// </summary>
    Task DeleteAsync(GtfsFeed feed, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a feed with the given URL already exists
    /// </summary>
    Task<bool> ExistsByUrlAsync(string feedUrl, CancellationToken cancellationToken = default);
}
