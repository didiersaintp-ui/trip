using DataIngestor.Domain.Entities;

namespace DataIngestor.Domain.Repositories;

/// <summary>
/// Repository interface for networks
/// </summary>
public interface INetworkRepository
{
    /// <summary>
    /// Gets a network by ID
    /// </summary>
    Task<Network?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a network by code
    /// </summary>
    Task<Network?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets networks by GTFS feed ID
    /// </summary>
    Task<IReadOnlyList<Network>> GetByFeedIdAsync(Guid feedId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all networks
    /// </summary>
    Task<IReadOnlyList<Network>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new network
    /// </summary>
    Task<Network> AddAsync(Network network, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing network
    /// </summary>
    Task UpdateAsync(Network network, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a network
    /// </summary>
    Task DeleteAsync(Network network, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a network with the given code already exists
    /// </summary>
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);
}
