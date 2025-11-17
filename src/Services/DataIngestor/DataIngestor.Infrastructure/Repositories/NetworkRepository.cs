using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Repositories;
using DataIngestor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DataIngestor.Infrastructure.Repositories;

/// <summary>
/// Implementation of INetworkRepository
/// </summary>
public sealed class NetworkRepository : INetworkRepository
{
    private readonly DataIngestorDbContext _context;

    public NetworkRepository(DataIngestorDbContext context)
    {
        _context = context;
    }

    public async Task<Network?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Networks
            .Include(n => n.Agencies)
            .Include(n => n.Routes)
            .Include(n => n.Stops)
            .Include(n => n.Trips)
            .FirstOrDefaultAsync(n => n.Id == id && !n.IsDeleted, cancellationToken);
    }

    public async Task<Network?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _context.Networks
            .Include(n => n.Agencies)
            .Include(n => n.Routes)
            .Include(n => n.Stops)
            .Include(n => n.Trips)
            .FirstOrDefaultAsync(n => n.Code == code && !n.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<Network>> GetByFeedIdAsync(Guid feedId, CancellationToken cancellationToken = default)
    {
        return await _context.Networks
            .Where(n => n.GtfsFeedId == feedId && !n.IsDeleted)
            .OrderBy(n => n.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Network>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Networks
            .Where(n => !n.IsDeleted)
            .OrderBy(n => n.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Network> AddAsync(Network network, CancellationToken cancellationToken = default)
    {
        await _context.Networks.AddAsync(network, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return network;
    }

    public async Task UpdateAsync(Network network, CancellationToken cancellationToken = default)
    {
        _context.Networks.Update(network);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Network network, CancellationToken cancellationToken = default)
    {
        network.Delete();
        _context.Networks.Update(network);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _context.Networks
            .AnyAsync(n => n.Code == code && !n.IsDeleted, cancellationToken);
    }
}
