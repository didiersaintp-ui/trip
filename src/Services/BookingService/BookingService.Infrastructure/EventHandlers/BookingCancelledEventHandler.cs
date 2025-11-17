using BookingService.Domain.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BookingService.Infrastructure.EventHandlers;

/// <summary>
/// Handles BookingCancelledEvent and publishes to event bus
/// </summary>
public class BookingCancelledEventHandler : INotificationHandler<BookingCancelledEvent>
{
    private readonly ILogger<BookingCancelledEventHandler> _logger;
    // private readonly IEventBus _eventBus; // Inject event bus in production

    public BookingCancelledEventHandler(ILogger<BookingCancelledEventHandler> logger)
    {
        _logger = logger;
    }

    public async Task Handle(BookingCancelledEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Booking cancelled: {BookingReference} for user {UserId}. Reason: {Reason}. Refund: {RefundAmount}",
            notification.BookingReference,
            notification.UserId,
            notification.Reason,
            notification.RefundAmount);

        // STUB: Publish to event bus
        // await _eventBus.PublishAsync("booking.cancelled", notification, cancellationToken);

        // Subscribers:
        // - NotificationService: Send cancellation confirmation
        // - PaymentService: Process refund if applicable
        // - TransportApiService: Cancel reservations with transport operators

        await Task.CompletedTask;
    }
}
