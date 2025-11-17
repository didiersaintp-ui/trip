using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Infrastructure.EventHandlers;

/// <summary>
/// Event handler pour les rappels de réservation
/// Souscrit aux événements du Booking-Service
/// </summary>
public class BookingReminderEventHandler
{
    private readonly IMediator _mediator;
    private readonly ILogger<BookingReminderEventHandler> _logger;

    public BookingReminderEventHandler(
        IMediator mediator,
        ILogger<BookingReminderEventHandler> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Traite un événement de réservation créée
    /// </summary>
    public async Task HandleBookingCreatedAsync(BookingCreatedEvent bookingEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing booking created event {BookingId}", bookingEvent.BookingId);

            // Envoyer une confirmation immédiate
            var confirmationCommand = new SendNotificationCommand
            {
                UserId = bookingEvent.UserId,
                Type = NotificationType.Confirmation,
                Priority = Priority.Normal,
                Title = "Réservation confirmée",
                Body = $"Votre réservation {bookingEvent.BookingReference} a été confirmée. Départ le {bookingEvent.DepartureTime:dd/MM/yyyy à HH:mm}",
                ActionUrl = $"maas://bookings/{bookingEvent.BookingId}",
                Language = "fr",
                Tags = new List<string> { "booking", "confirmation", bookingEvent.BookingId }
            };

            await _mediator.Send(confirmationCommand, cancellationToken);

            // Planifier un rappel 1h avant le départ (sera traité par un background job)
            var reminderTime = bookingEvent.DepartureTime.AddHours(-1);
            if (reminderTime > DateTime.UtcNow)
            {
                var reminderCommand = new SendNotificationCommand
                {
                    UserId = bookingEvent.UserId,
                    Type = NotificationType.Reminder,
                    Priority = Priority.High,
                    Title = "Rappel de départ",
                    Body = $"Votre départ est prévu dans 1 heure. Réservation: {bookingEvent.BookingReference}",
                    ActionUrl = $"maas://bookings/{bookingEvent.BookingId}",
                    Language = "fr",
                    ExpiresAt = bookingEvent.DepartureTime,
                    Tags = new List<string> { "booking", "reminder", bookingEvent.BookingId }
                };

                // Dans une implémentation réelle, on utiliserait un scheduler (Hangfire, Quartz.NET)
                // Pour l'instant, on crée la notification qui sera envoyée plus tard
                await _mediator.Send(reminderCommand, cancellationToken);
            }

            _logger.LogInformation("Booking notifications created for booking {BookingId}", bookingEvent.BookingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling booking created event {BookingId}", bookingEvent.BookingId);
        }
    }

    /// <summary>
    /// Traite un événement de réservation annulée
    /// </summary>
    public async Task HandleBookingCancelledAsync(BookingCancelledEvent bookingEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing booking cancelled event {BookingId}", bookingEvent.BookingId);

            var command = new SendNotificationCommand
            {
                UserId = bookingEvent.UserId,
                Type = NotificationType.Update,
                Priority = Priority.Normal,
                Title = "Réservation annulée",
                Body = $"Votre réservation {bookingEvent.BookingReference} a été annulée.",
                ActionUrl = $"maas://bookings/{bookingEvent.BookingId}",
                Language = "fr",
                Tags = new List<string> { "booking", "cancellation", bookingEvent.BookingId }
            };

            await _mediator.Send(command, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling booking cancelled event {BookingId}", bookingEvent.BookingId);
        }
    }
}

/// <summary>
/// Événement de réservation créée
/// </summary>
public class BookingCreatedEvent
{
    public string BookingId { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public DateTime DepartureTime { get; set; }
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Événement de réservation annulée
/// </summary>
public class BookingCancelledEvent
{
    public string BookingId { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public DateTime CancelledAt { get; set; }
}
