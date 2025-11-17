using BuildingBlocks.EventBus.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;
using PaymentService.Domain.Repositories;

namespace PaymentService.Infrastructure.EventHandlers;

/// <summary>
/// Handler for PaymentCompleted domain event
/// Publishes PaymentCompletedIntegrationEvent to event bus for other services
/// </summary>
public class PaymentCompletedEventHandler : INotificationHandler<Domain.Events.PaymentCompletedEvent>
{
    private readonly IEventBus _eventBus;
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILogger<PaymentCompletedEventHandler> _logger;

    public PaymentCompletedEventHandler(
        IEventBus eventBus,
        IPaymentRepository paymentRepository,
        ILogger<PaymentCompletedEventHandler> logger)
    {
        _eventBus = eventBus;
        _paymentRepository = paymentRepository;
        _logger = logger;
    }

    public async Task Handle(
        Domain.Events.PaymentCompletedEvent domainEvent,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Handling PaymentCompletedEvent for payment {PaymentId}, booking {BookingId}",
            domainEvent.PaymentId,
            domainEvent.BookingId);

        try
        {
            // Create integration event
            var integrationEvent = new PaymentCompletedIntegrationEvent(
                domainEvent.PaymentId,
                domainEvent.BookingId,
                domainEvent.UserId,
                domainEvent.Amount.Amount,
                domainEvent.Amount.Currency,
                domainEvent.PaymentMethod.ToString(),
                domainEvent.StripeChargeId);

            // Publish to event bus
            await _eventBus.PublishAsync(integrationEvent, cancellationToken);

            _logger.LogInformation(
                "Published PaymentCompletedIntegrationEvent for payment {PaymentId}",
                domainEvent.PaymentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error publishing PaymentCompletedIntegrationEvent for payment {PaymentId}",
                domainEvent.PaymentId);
            throw;
        }
    }
}
