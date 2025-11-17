using BookingService.Domain.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BookingService.Infrastructure.EventHandlers;

/// <summary>
/// Handles BookingCreatedEvent and publishes to event bus
/// In production, this would publish to RabbitMQ, Azure Service Bus, or similar
/// </summary>
public class BookingCreatedEventHandler : INotificationHandler<BookingCreatedEvent>
{
    private readonly ILogger<BookingCreatedEventHandler> _logger;
    // private readonly IEventBus _eventBus; // Inject event bus in production

    public BookingCreatedEventHandler(ILogger<BookingCreatedEventHandler> logger)
    {
        _logger = logger;
    }

    public async Task Handle(BookingCreatedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Booking created: {BookingReference} for user {UserId}. Total: {Price} {Currency}. Expires at {ExpiresAt}",
            notification.BookingReference,
            notification.UserId,
            notification.TotalPrice,
            notification.Currency,
            notification.ExpiresAt);

        // STUB: Publish to event bus for other services to consume
        // await _eventBus.PublishAsync("booking.created", notification, cancellationToken);

        // Other services that might subscribe:
        // - NotificationService: Send confirmation email/SMS
        // - PaymentService: Create pending payment
        // - AnalyticsService: Track booking metrics

        await Task.CompletedTask;
    }
}
