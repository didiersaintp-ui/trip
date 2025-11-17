using DataIngestor.Domain.Entities;
using DataIngestor.Domain.Enums;
using DataIngestor.Domain.Repositories;
using DataIngestor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DataIngestor.Infrastructure.Repositories;

/// <summary>
/// Implementation of IGtfsFeedRepository
/// </summary>
public sealed class GtfsFeedRepository : IGtfsFeedRepository
{
    private readonly DataIngestorDbContext _context;

    public GtfsFeedRepository(DataIngestorDbContext context)
    {
        _context = context;
    }

    public async Task<GtfsFeed?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.GtfsFeeds
            .FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted, cancellationToken);
    }

    public async Task<GtfsFeed?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken = default)
    {
        return await _context.GtfsFeeds
            .FirstOrDefaultAsync(f => f.ExternalId == externalId && !f.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<GtfsFeed>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.GtfsFeeds
            .Where(f => !f.IsDeleted)
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GtfsFeed>> GetByStatusAsync(FeedStatus status, CancellationToken cancellationToken = default)
    {
        return await _context.GtfsFeeds
            .Where(f => f.Status == status && !f.IsDeleted)
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GtfsFeed>> GetAutoSyncEnabledAsync(CancellationToken cancellationToken = default)
    {
        return await _context.GtfsFeeds
            .Where(f => f.AutoSyncEnabled && !f.IsDeleted)
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GtfsFeed>> GetByCountryCodeAsync(string countryCode, CancellationToken cancellationToken = default)
    {
        return await _context.GtfsFeeds
            .Where(f => f.CountryCode == countryCode && !f.IsDeleted)
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<GtfsFeed> AddAsync(GtfsFeed feed, CancellationToken cancellationToken = default)
    {
        await _context.GtfsFeeds.AddAsync(feed, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return feed;
    }

    public async Task UpdateAsync(GtfsFeed feed, CancellationToken cancellationToken = default)
    {
        _context.GtfsFeeds.Update(feed);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(GtfsFeed feed, CancellationToken cancellationToken = default)
    {
        feed.Delete();
        _context.GtfsFeeds.Update(feed);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsByUrlAsync(string feedUrl, CancellationToken cancellationToken = default)
    {
        return await _context.GtfsFeeds
            .AnyAsync(f => f.FeedUrl == feedUrl && !f.IsDeleted, cancellationToken);
    }
}
