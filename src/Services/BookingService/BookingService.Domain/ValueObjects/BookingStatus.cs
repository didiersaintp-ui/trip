namespace BookingService.Domain.ValueObjects;

/// <summary>
/// Represents the status of a booking in its lifecycle
/// </summary>
public enum BookingStatus
{
    /// <summary>
    /// Booking created but not yet confirmed (awaiting payment)
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Booking confirmed after successful payment
    /// </summary>
    Confirmed = 1,

    /// <summary>
    /// Booking cancelled by user or system
    /// </summary>
    Cancelled = 2,

    /// <summary>
    /// Booking completed (trip finished)
    /// </summary>
    Completed = 3,

    /// <summary>
    /// Booking expired due to non-payment (after 15 minutes)
    /// </summary>
    Expired = 4
}
