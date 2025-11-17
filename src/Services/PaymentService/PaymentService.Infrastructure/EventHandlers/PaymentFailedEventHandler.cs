using BuildingBlocks.EventBus.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;
using PaymentService.Domain.Repositories;

namespace PaymentService.Infrastructure.EventHandlers;

/// <summary>
/// Handler for PaymentFailed domain event
/// Publishes PaymentFailedIntegrationEvent to event bus for other services
/// </summary>
public class PaymentFailedEventHandler : INotificationHandler<Domain.Events.PaymentFailedEvent>
{
    private readonly IEventBus _eventBus;
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILogger<PaymentFailedEventHandler> _logger;

    public PaymentFailedEventHandler(
        IEventBus eventBus,
        IPaymentRepository paymentRepository,
        ILogger<PaymentFailedEventHandler> logger)
    {
        _eventBus = eventBus;
        _paymentRepository = paymentRepository;
        _logger = logger;
    }

    public async Task Handle(
        Domain.Events.PaymentFailedEvent domainEvent,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Handling PaymentFailedEvent for payment {PaymentId}, booking {BookingId}",
            domainEvent.PaymentId,
            domainEvent.BookingId);

        try
        {
            // Create integration event
            var integrationEvent = new PaymentFailedIntegrationEvent(
                domainEvent.PaymentId,
                domainEvent.BookingId,
                domainEvent.UserId,
                domainEvent.Amount.Amount,
                domainEvent.Amount.Currency,
                domainEvent.FailureReason);

            // Publish to event bus
            await _eventBus.PublishAsync(integrationEvent, cancellationToken);

            _logger.LogInformation(
                "Published PaymentFailedIntegrationEvent for payment {PaymentId}",
                domainEvent.PaymentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error publishing PaymentFailedIntegrationEvent for payment {PaymentId}",
                domainEvent.PaymentId);
            throw;
        }
    }
}
