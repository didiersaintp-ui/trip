namespace NotificationService.Domain.ValueObjects;

/// <summary>
/// Priorité de la notification
/// </summary>
public enum Priority
{
    /// <summary>
    /// Basse priorité (marketing, promotions)
    /// </summary>
    Low = 1,

    /// <summary>
    /// Priorité normale (updates, confirmations)
    /// </summary>
    Normal = 2,

    /// <summary>
    /// Haute priorité (rappels, alertes)
    /// </summary>
    High = 3,

    /// <summary>
    /// Urgente (incidents majeurs, urgences)
    /// </summary>
    Urgent = 4
}
