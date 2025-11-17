using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a service calendar (defines when service is available)
/// GTFS: calendar.txt
/// </summary>
public sealed class Calendar : BaseEntity
{
    /// <summary>
    /// Network this calendar belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS service_id (uniquely identifies a set of dates when service is available)
    /// </summary>
    public string ServiceId { get; private set; }

    /// <summary>
    /// Service runs on Mondays
    /// </summary>
    public bool Monday { get; private set; }

    /// <summary>
    /// Service runs on Tuesdays
    /// </summary>
    public bool Tuesday { get; private set; }

    /// <summary>
    /// Service runs on Wednesdays
    /// </summary>
    public bool Wednesday { get; private set; }

    /// <summary>
    /// Service runs on Thursdays
    /// </summary>
    public bool Thursday { get; private set; }

    /// <summary>
    /// Service runs on Fridays
    /// </summary>
    public bool Friday { get; private set; }

    /// <summary>
    /// Service runs on Saturdays
    /// </summary>
    public bool Saturday { get; private set; }

    /// <summary>
    /// Service runs on Sundays
    /// </summary>
    public bool Sunday { get; private set; }

    /// <summary>
    /// Start date of service (inclusive)
    /// </summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>
    /// End date of service (inclusive)
    /// </summary>
    public DateOnly EndDate { get; private set; }

    private Calendar() : base()
    {
        ServiceId = string.Empty;
    }

    private Calendar(
        Guid networkId,
        string serviceId,
        bool monday,
        bool tuesday,
        bool wednesday,
        bool thursday,
        bool friday,
        bool saturday,
        bool sunday,
        DateOnly startDate,
        DateOnly endDate) : base()
    {
        NetworkId = networkId;
        ServiceId = serviceId;
        Monday = monday;
        Tuesday = tuesday;
        Wednesday = wednesday;
        Thursday = thursday;
        Friday = friday;
        Saturday = saturday;
        Sunday = sunday;
        StartDate = startDate;
        EndDate = endDate;
    }

    /// <summary>
    /// Creates a new calendar entry
    /// </summary>
    public static Calendar Create(
        Guid networkId,
        string serviceId,
        bool monday,
        bool tuesday,
        bool wednesday,
        bool thursday,
        bool friday,
        bool saturday,
        bool sunday,
        DateOnly startDate,
        DateOnly endDate)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(serviceId))
            throw new ArgumentException("Service ID is required", nameof(serviceId));

        if (startDate > endDate)
            throw new ArgumentException("Start date must be before or equal to end date");

        return new Calendar(networkId, serviceId, monday, tuesday, wednesday, thursday, friday, saturday, sunday, startDate, endDate);
    }

    /// <summary>
    /// Checks if service runs on a specific date
    /// </summary>
    public bool IsActiveOn(DateOnly date)
    {
        if (date < StartDate || date > EndDate)
            return false;

        return date.DayOfWeek switch
        {
            DayOfWeek.Monday => Monday,
            DayOfWeek.Tuesday => Tuesday,
            DayOfWeek.Wednesday => Wednesday,
            DayOfWeek.Thursday => Thursday,
            DayOfWeek.Friday => Friday,
            DayOfWeek.Saturday => Saturday,
            DayOfWeek.Sunday => Sunday,
            _ => false
        };
    }
}
