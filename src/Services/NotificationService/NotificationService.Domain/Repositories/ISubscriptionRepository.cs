using NotificationService.Domain.Entities;

namespace NotificationService.Domain.Repositories;

/// <summary>
/// Repository pour les abonnements
/// </summary>
public interface ISubscriptionRepository
{
    /// <summary>
    /// Récupère un abonnement par son ID
    /// </summary>
    Task<Subscription?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les abonnements d'un utilisateur
    /// </summary>
    Task<List<Subscription>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les abonnements actifs d'un utilisateur
    /// </summary>
    Task<List<Subscription>> GetActiveByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les abonnements par ressource
    /// </summary>
    Task<List<Subscription>> GetByResourceIdAsync(string resourceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les abonnements par type
    /// </summary>
    Task<List<Subscription>> GetByTypeAsync(SubscriptionType type, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les utilisateurs abonnés à une ressource
    /// </summary>
    Task<List<Guid>> GetSubscribedUserIdsAsync(string resourceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Récupère les abonnements expirés
    /// </summary>
    Task<List<Subscription>> GetExpiredSubscriptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Vérifie si un utilisateur est abonné à une ressource
    /// </summary>
    Task<bool> IsUserSubscribedAsync(Guid userId, string resourceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ajoute un abonnement
    /// </summary>
    Task AddAsync(Subscription subscription, CancellationToken cancellationToken = default);

    /// <summary>
    /// Met à jour un abonnement
    /// </summary>
    Task UpdateAsync(Subscription subscription, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime un abonnement
    /// </summary>
    Task DeleteAsync(Subscription subscription, CancellationToken cancellationToken = default);

    /// <summary>
    /// Supprime les abonnements expirés
    /// </summary>
    Task DeleteExpiredSubscriptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sauvegarde les changements
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
