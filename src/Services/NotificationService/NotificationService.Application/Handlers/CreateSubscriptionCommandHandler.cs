using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class CreateSubscriptionCommandHandler : IRequestHandler<CreateSubscriptionCommand, CreateSubscriptionResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ILogger<CreateSubscriptionCommandHandler> _logger;

    public CreateSubscriptionCommandHandler(
        ISubscriptionRepository subscriptionRepository,
        ILogger<CreateSubscriptionCommandHandler> logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _logger = logger;
    }

    public async Task<CreateSubscriptionResult> Handle(CreateSubscriptionCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Vérifier si l'abonnement existe déjà
            var isAlreadySubscribed = await _subscriptionRepository.IsUserSubscribedAsync(
                request.UserId, request.ResourceId, cancellationToken);

            if (isAlreadySubscribed)
            {
                return new CreateSubscriptionResult
                {
                    SubscriptionId = Guid.Empty,
                    IsSuccess = false,
                    ErrorMessage = "User is already subscribed to this resource"
                };
            }

            var subscription = new Subscription
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Type = request.Type,
                ResourceId = request.ResourceId,
                ResourceName = request.ResourceName,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = request.ExpiresAt,
                Filters = new SubscriptionFilters
                {
                    ReceiveDisruptionAlerts = request.Filters?.ReceiveDisruptionAlerts ?? true,
                    ReceiveDelayAlerts = request.Filters?.ReceiveDelayAlerts ?? true,
                    MinDelayThresholdMinutes = request.Filters?.MinDelayThresholdMinutes ?? 5,
                    ReceiveScheduleChanges = request.Filters?.ReceiveScheduleChanges ?? true,
                    ReceivePlannedWorks = request.Filters?.ReceivePlannedWorks ?? false,
                    ActiveDaysOfWeek = request.Filters?.ActiveDaysOfWeek ?? new List<int>(),
                    ActiveHoursStart = request.Filters?.ActiveHoursStart,
                    ActiveHoursEnd = request.Filters?.ActiveHoursEnd
                }
            };

            await _subscriptionRepository.AddAsync(subscription, cancellationToken);
            await _subscriptionRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Subscription {SubscriptionId} created for user {UserId} to resource {ResourceId}",
                subscription.Id, request.UserId, request.ResourceId);

            return new CreateSubscriptionResult
            {
                SubscriptionId = subscription.Id,
                IsSuccess = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating subscription for user {UserId}", request.UserId);
            return new CreateSubscriptionResult
            {
                SubscriptionId = Guid.Empty,
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
