using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class DeleteSubscriptionCommandHandler : IRequestHandler<DeleteSubscriptionCommand, DeleteSubscriptionResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ILogger<DeleteSubscriptionCommandHandler> _logger;

    public DeleteSubscriptionCommandHandler(
        ISubscriptionRepository subscriptionRepository,
        ILogger<DeleteSubscriptionCommandHandler> logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _logger = logger;
    }

    public async Task<DeleteSubscriptionResult> Handle(DeleteSubscriptionCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var subscription = await _subscriptionRepository.GetByIdAsync(request.SubscriptionId, cancellationToken);
            if (subscription == null)
            {
                return new DeleteSubscriptionResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Subscription not found"
                };
            }

            // Vérifier que l'abonnement appartient bien à l'utilisateur
            if (subscription.UserId != request.UserId)
            {
                return new DeleteSubscriptionResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Unauthorized: subscription belongs to another user"
                };
            }

            await _subscriptionRepository.DeleteAsync(subscription, cancellationToken);
            await _subscriptionRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Subscription {SubscriptionId} deleted successfully", request.SubscriptionId);

            return new DeleteSubscriptionResult
            {
                IsSuccess = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting subscription {SubscriptionId}", request.SubscriptionId);
            return new DeleteSubscriptionResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
