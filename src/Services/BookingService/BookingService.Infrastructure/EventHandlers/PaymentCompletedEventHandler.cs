using BookingService.Application.Sagas;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BookingService.Infrastructure.EventHandlers;

/// <summary>
/// Handles payment completion events from Payment Service
/// This is subscribed to the event bus and triggers the saga
/// </summary>
public class PaymentCompletedEventHandler : INotificationHandler<PaymentCompletedEvent>
{
    private readonly BookingPaymentSaga _saga;
    private readonly ILogger<PaymentCompletedEventHandler> _logger;

    public PaymentCompletedEventHandler(
        BookingPaymentSaga saga,
        ILogger<PaymentCompletedEventHandler> logger)
    {
        _saga = saga;
        _logger = logger;
    }

    public async Task Handle(PaymentCompletedEvent notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Received payment completed event for booking {BookingId}, payment {PaymentId}",
            notification.BookingId,
            notification.PaymentId);

        try
        {
            await _saga.HandlePaymentCompletedAsync(
                notification.BookingId,
                notification.PaymentId,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to handle payment completed event for booking {BookingId}",
                notification.BookingId);
            throw;
        }
    }
}
