using MediatR;
using NotificationService.Application.DTOs;

namespace NotificationService.Application.Queries;

/// <summary>
/// Query pour récupérer les abonnements d'un utilisateur
/// </summary>
public class GetUserSubscriptionsQuery : IRequest<List<SubscriptionDto>>
{
    public Guid UserId { get; set; }
    public bool ActiveOnly { get; set; } = true;
}
