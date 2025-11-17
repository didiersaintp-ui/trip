using Microsoft.EntityFrameworkCore;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.ValueObjects;
using NotificationService.Infrastructure.Persistence;

namespace NotificationService.Infrastructure.Repositories;

/// <summary>
/// Implémentation du repository pour les devices
/// </summary>
public class DeviceRepository : IDeviceRepository
{
    private readonly NotificationDbContext _context;

    public DeviceRepository(NotificationDbContext context)
    {
        _context = context;
    }

    public async Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<Device?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .FirstOrDefaultAsync(d => d.Token == token, cancellationToken);
    }

    public async Task<List<Device>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.LastActiveAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Device>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Where(d => d.UserId == userId && d.IsActive)
            .OrderByDescending(d => d.LastActiveAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Device>> GetByPlatformAsync(DevicePlatform platform, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Where(d => d.Platform == platform && d.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Device>> GetInactiveDevicesSinceAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        return await _context.Devices
            .Where(d => d.LastActiveAt < since)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Device device, CancellationToken cancellationToken = default)
    {
        await _context.Devices.AddAsync(device, cancellationToken);
    }

    public Task UpdateAsync(Device device, CancellationToken cancellationToken = default)
    {
        _context.Devices.Update(device);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Device device, CancellationToken cancellationToken = default)
    {
        _context.Devices.Remove(device);
        return Task.CompletedTask;
    }

    public async Task DeleteInactiveDevicesAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        await _context.Devices
            .Where(d => d.LastActiveAt < since)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}
