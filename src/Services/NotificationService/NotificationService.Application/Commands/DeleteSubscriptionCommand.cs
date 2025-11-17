using MediatR;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour supprimer un abonnement
/// </summary>
public class DeleteSubscriptionCommand : IRequest<DeleteSubscriptionResult>
{
    public Guid SubscriptionId { get; set; }
    public Guid UserId { get; set; }
}

public class DeleteSubscriptionResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}
