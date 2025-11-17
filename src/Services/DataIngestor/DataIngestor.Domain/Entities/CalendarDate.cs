using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents an exception to the service calendar
/// GTFS: calendar_dates.txt
/// </summary>
public sealed class CalendarDate : BaseEntity
{
    /// <summary>
    /// Network this calendar date belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS service_id
    /// </summary>
    public string ServiceId { get; private set; }

    /// <summary>
    /// Date when the exception occurs
    /// </summary>
    public DateOnly Date { get; private set; }

    /// <summary>
    /// Exception type: 1 = service added, 2 = service removed
    /// </summary>
    public int ExceptionType { get; private set; }

    private CalendarDate() : base()
    {
        ServiceId = string.Empty;
    }

    private CalendarDate(
        Guid networkId,
        string serviceId,
        DateOnly date,
        int exceptionType) : base()
    {
        NetworkId = networkId;
        ServiceId = serviceId;
        Date = date;
        ExceptionType = exceptionType;
    }

    /// <summary>
    /// Creates a new calendar date exception
    /// </summary>
    public static CalendarDate Create(
        Guid networkId,
        string serviceId,
        DateOnly date,
        int exceptionType)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(serviceId))
            throw new ArgumentException("Service ID is required", nameof(serviceId));

        if (exceptionType != 1 && exceptionType != 2)
            throw new ArgumentException("Exception type must be 1 (added) or 2 (removed)", nameof(exceptionType));

        return new CalendarDate(networkId, serviceId, date, exceptionType);
    }

    /// <summary>
    /// True if service is added on this date
    /// </summary>
    public bool IsServiceAdded => ExceptionType == 1;

    /// <summary>
    /// True if service is removed on this date
    /// </summary>
    public bool IsServiceRemoved => ExceptionType == 2;
}
