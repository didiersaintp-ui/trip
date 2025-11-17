namespace BookingService.Domain.ValueObjects;

/// <summary>
/// Represents the type of passenger for pricing purposes
/// </summary>
public enum PassengerType
{
    /// <summary>
    /// Adult passenger (default pricing)
    /// </summary>
    Adult = 0,

    /// <summary>
    /// Child passenger (4-11 years, discounted)
    /// </summary>
    Child = 1,

    /// <summary>
    /// Senior passenger (65+ years, discounted)
    /// </summary>
    Senior = 2,

    /// <summary>
    /// Student passenger (with valid ID, discounted)
    /// </summary>
    Student = 3,

    /// <summary>
    /// Infant (0-3 years, free or minimal charge)
    /// </summary>
    Infant = 4,

    /// <summary>
    /// Youth (12-25 years, discounted)
    /// </summary>
    Youth = 5,

    /// <summary>
    /// Disabled person (with valid card, discounted)
    /// </summary>
    Disabled = 6
}
