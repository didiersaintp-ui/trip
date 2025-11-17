using BuildingBlocks.EventBus.Abstractions;
using Microsoft.Extensions.Logging;

namespace PaymentService.Infrastructure.EventHandlers;

/// <summary>
/// Handler for BookingCreatedIntegrationEvent
/// Prepares the payment service for incoming payment requests
/// </summary>
public class BookingCreatedEventHandler : IIntegrationEventHandler<BookingCreatedIntegrationEvent>
{
    private readonly ILogger<BookingCreatedEventHandler> _logger;

    public BookingCreatedEventHandler(ILogger<BookingCreatedEventHandler> logger)
    {
        _logger = logger;
    }

    public async Task HandleAsync(
        BookingCreatedIntegrationEvent @event,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Received BookingCreatedEvent for booking {BookingId}, user {UserId}, amount {Amount} {Currency}",
            @event.BookingId,
            @event.UserId,
            @event.TotalAmount,
            @event.Currency);

        // In a real implementation, you might want to:
        // 1. Pre-validate the booking amount
        // 2. Check for fraud indicators
        // 3. Prepare payment intent in advance
        // 4. Cache booking details for payment correlation

        // For now, we just log it
        // The actual payment intent will be created when the user initiates payment

        await Task.CompletedTask;
    }
}
