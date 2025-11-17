using NotificationService.Domain.Entities;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Domain.Repositories;

/// <summary>
/// Repository pour les notifications
/// </summary>
public interface INotificationRepository
{
    /// <summary>
    /// Récupère une notification par son ID
    /// </summary>
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les notifications d'un utilisateur
    /// </summary>
    Task<List<Notification>> GetByUserIdAsync(Guid userId, int skip = 0, int take = 50, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les notifications par statut
    /// </summary>
    Task<List<Notification>> GetByStatusAsync(NotificationStatus status, int limit = 100, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les notifications en attente d'envoi
    /// </summary>
    Task<List<Notification>> GetPendingNotificationsAsync(int limit = 100, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les notifications expirées non traitées
    /// </summary>
    Task<List<Notification>> GetExpiredNotificationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ajoute une notification
    /// </summary>
    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ajoute plusieurs notifications
    /// </summary>
    Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken cancellationToken = default);

    /// <summary>
    /// Met à jour une notification
    /// </summary>
    Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime les anciennes notifications (nettoyage)
    /// </summary>
    Task DeleteOlderThanAsync(DateTime date, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compte les notifications d'un utilisateur
    /// </summary>
    Task<int> CountByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Compte les notifications non lues d'un utilisateur
    /// </summary>
    Task<int> CountUnreadByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sauvegarde les changements
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
