using Microsoft.EntityFrameworkCore;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Repositories;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Infrastructure.Repositories;

/// <summary>
/// Implémentation du repository pour les abonnements
/// </summary>
public class SubscriptionRepository : ISubscriptionRepository
{
    private readonly NotificationDbContext _context;

    public SubscriptionRepository(NotificationDbContext context)
    {
        _context = context;
    }

    public async Task<Subscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Subscriptions
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<List<Subscription>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Subscriptions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Subscription>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Subscriptions
            .Where(s => s.UserId == userId &&
                       s.IsActive &&
                       (s.ExpiresAt == null || s.ExpiresAt > now))
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Subscription>> GetByResourceIdAsync(string resourceId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Subscriptions
            .Where(s => s.ResourceId == resourceId &&
                       s.IsActive &&
                       (s.ExpiresAt == null || s.ExpiresAt > now))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Subscription>> GetByTypeAsync(SubscriptionType type, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Subscriptions
            .Where(s => s.Type == type &&
                       s.IsActive &&
                       (s.ExpiresAt == null || s.ExpiresAt > now))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Guid>> GetSubscribedUserIdsAsync(string resourceId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Subscriptions
            .Where(s => s.ResourceId == resourceId &&
                       s.IsActive &&
                       (s.ExpiresAt == null || s.ExpiresAt > now))
            .Select(s => s.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Subscription>> GetExpiredSubscriptionsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Subscriptions
            .Where(s => s.IsActive && s.ExpiresAt != null && s.ExpiresAt <= now)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsUserSubscribedAsync(Guid userId, string resourceId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Subscriptions
            .AnyAsync(s => s.UserId == userId &&
                          s.ResourceId == resourceId &&
                          s.IsActive &&
                          (s.ExpiresAt == null || s.ExpiresAt > now),
                cancellationToken);
    }

    public async Task AddAsync(Subscription subscription, CancellationToken cancellationToken = default)
    {
        await _context.Subscriptions.AddAsync(subscription, cancellationToken);
    }

    public Task UpdateAsync(Subscription subscription, CancellationToken cancellationToken = default)
    {
        _context.Subscriptions.Update(subscription);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Subscription subscription, CancellationToken cancellationToken = default)
    {
        _context.Subscriptions.Remove(subscription);
        return Task.CompletedTask;
    }

    public async Task DeleteExpiredSubscriptionsAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        await _context.Subscriptions
            .Where(s => s.ExpiresAt != null && s.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
