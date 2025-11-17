using BookingService.Domain.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BookingService.Infrastructure.EventHandlers;

/// <summary>
/// Handles BookingConfirmedEvent and publishes to event bus
/// </summary>
public class BookingConfirmedEventHandler : INotificationHandler<BookingConfirmedEvent>
{
    private readonly ILogger<BookingConfirmedEventHandler> _logger;
    // private readonly IEventBus _eventBus; // Inject event bus in production

    public BookingConfirmedEventHandler(ILogger<BookingConfirmedEventHandler> logger)
    {
        _logger = logger;
    }

    public async Task Handle(BookingConfirmedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Booking confirmed: {BookingReference} for user {UserId}. {TicketCount} tickets generated. Departure: {DepartureTime}",
            notification.BookingReference,
            notification.UserId,
            notification.TicketCount,
            notification.DepartureTime);

        // STUB: Publish to event bus
        // await _eventBus.PublishAsync("booking.confirmed", notification, cancellationToken);

        // Subscribers:
        // - NotificationService: Send tickets via email/push notification
        // - UserService: Update user's travel history
        // - AnalyticsService: Track conversion metrics

        await Task.CompletedTask;
    }
}
