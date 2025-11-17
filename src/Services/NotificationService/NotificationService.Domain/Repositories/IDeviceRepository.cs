using NotificationService.Domain.Entities;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Domain.Repositories;

/// <summary>
/// Repository pour les devices
/// </summary>
public interface IDeviceRepository
{
    /// <summary>
    /// Récupère un device par son ID
    /// </summary>
    Task<Device?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère un device par son token
    /// </summary>
    Task<Device?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les devices d'un utilisateur
    /// </summary>
    Task<List<Device>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les devices actifs d'un utilisateur
    /// </summary>
    Task<List<Device>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les devices par plateforme
    /// </summary>
    Task<List<Device>> GetByPlatformAsync(DevicePlatform platform, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les devices inactifs depuis une date
    /// </summary>
    Task<List<Device>> GetInactiveDevicesSinceAsync(DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ajoute un device
    /// </summary>
    Task AddAsync(Device device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Met à jour un device
    /// </summary>
    Task UpdateAsync(Device device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime un device
    /// </summary>
    Task DeleteAsync(Device device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime les devices inactifs
    /// </summary>
    Task DeleteInactiveDevicesAsync(DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sauvegarde les changements
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
