using BookingService.Application.Commands;
using BookingService.Domain.Events;
using BookingService.Domain.Repositories;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BookingService.Application.Sagas;

/// <summary>
/// Saga orchestrating the booking-payment-confirmation workflow
/// 1. Booking created (Pending status, 15min expiration)
/// 2. Payment initiated
/// 3. Payment completed -> Confirm booking & generate tickets
/// 4. Payment failed -> Cancel booking
/// 5. Timeout expired -> Mark booking as Expired
/// </summary>
public class BookingPaymentSaga
{
    private readonly IMediator _mediator;
    private readonly IBookingRepository _bookingRepository;
    private readonly ILogger<BookingPaymentSaga> _logger;

    public BookingPaymentSaga(
        IMediator mediator,
        IBookingRepository bookingRepository,
        ILogger<BookingPaymentSaga> logger)
    {
        _mediator = mediator;
        _bookingRepository = bookingRepository;
        _logger = logger;
    }

    /// <summary>
    /// Handle payment completed event from Payment Service
    /// </summary>
    public async Task HandlePaymentCompletedAsync(Guid bookingId, Guid paymentId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Payment {PaymentId} completed for booking {BookingId}. Confirming booking...", paymentId, bookingId);

        try
        {
            var command = new ConfirmBookingCommand(bookingId, paymentId);
            await _mediator.Send(command, cancellationToken);

            _logger.LogInformation("Booking {BookingId} confirmed successfully", bookingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to confirm booking {BookingId} after payment {PaymentId}", bookingId, paymentId);
            throw;
        }
    }

    /// <summary>
    /// Handle payment failed event from Payment Service
    /// </summary>
    public async Task HandlePaymentFailedAsync(Guid bookingId, string reason, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("Payment failed for booking {BookingId}. Reason: {Reason}. Cancelling booking...", bookingId, reason);

        try
        {
            var command = new CancelBookingCommand(bookingId, $"Payment failed: {reason}");
            await _mediator.Send(command, cancellationToken);

            _logger.LogInformation("Booking {BookingId} cancelled due to payment failure", bookingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel booking {BookingId} after payment failure", bookingId);
            throw;
        }
    }

    /// <summary>
    /// Handle booking expiration (called by background job)
    /// </summary>
    public async Task HandleBookingExpirationAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Checking for expired bookings...");

        var expiredBookings = await _bookingRepository.GetExpiredBookingsAsync(cancellationToken);

        foreach (var booking in expiredBookings)
        {
            try
            {
                _logger.LogInformation("Marking booking {BookingId} as expired", booking.Id);
                booking.MarkAsExpired();
                await _bookingRepository.UpdateAsync(booking, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to mark booking {BookingId} as expired", booking.Id);
            }
        }

        await _bookingRepository.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Expired {Count} bookings", expiredBookings.Count());
    }
}

/// <summary>
/// Event from Payment Service indicating payment completion
/// </summary>
public class PaymentCompletedEvent : INotification
{
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public decimal Amount { get; set; }
    public DateTime CompletedAt { get; set; }
}

/// <summary>
/// Event from Payment Service indicating payment failure
/// </summary>
public class PaymentFailedEvent : INotification
{
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime FailedAt { get; set; }
}

/// <summary>
/// Handler for PaymentCompletedEvent
/// </summary>
public class PaymentCompletedEventHandler : INotificationHandler<PaymentCompletedEvent>
{
    private readonly BookingPaymentSaga _saga;

    public PaymentCompletedEventHandler(BookingPaymentSaga saga)
    {
        _saga = saga;
    }

    public async Task Handle(PaymentCompletedEvent notification, CancellationToken cancellationToken)
    {
        await _saga.HandlePaymentCompletedAsync(notification.BookingId, notification.PaymentId, cancellationToken);
    }
}

/// <summary>
/// Handler for PaymentFailedEvent
/// </summary>
public class PaymentFailedEventHandler : INotificationHandler<PaymentFailedEvent>
{
    private readonly BookingPaymentSaga _saga;

    public PaymentFailedEventHandler(BookingPaymentSaga saga)
    {
        _saga = saga;
    }

    public async Task Handle(PaymentFailedEvent notification, CancellationToken cancellationToken)
    {
        await _saga.HandlePaymentFailedAsync(notification.BookingId, notification.Reason, cancellationToken);
    }
}
